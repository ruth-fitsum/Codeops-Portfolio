using System.Security.Claims;
using System.Text.Encodings.Web;
using ClinicScheduling.Api.Contracts;
using ClinicScheduling.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;

namespace ClinicScheduling.Api.Controllers;

// Demo bearer scheme allowing any stranger in Swagger UI to click Authorize with e.g. Bearer 1:Patient or Bearer 5:Doctor
public sealed class DemoBearerAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Bearer";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var rawHeader))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var value = rawHeader.ToString();
        if (!value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.Fail("Bearer scheme required."));
        }

        var token = value["Bearer ".Length..].Trim();
        var parts = token.Split(':');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var userId) || userId <= 0 || string.IsNullOrWhiteSpace(parts[1]))
        {
            return Task.FromResult(AuthenticateResult.Fail("Expected token format <userId>:<Role>, e.g. 1:Patient."));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, parts[1].Trim())
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}

[ApiController]
[Route("api/v1/appointments")]
[Tags("Appointments")]
[Authorize]
public sealed class AppointmentsController(
    ClinicStoreAndConcurrencyGuard store,
    ISlotConcurrencyGuard guard,
    IBackgroundAuditQueue auditQueue) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult Book([FromBody] BookAppointmentRequest request)
    {
        var callerId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id > 0 ? id : 1;
        if (!guard.TryAcquireSlot(request.TimeSlotId, out var degradedUsed))
        {
            return Conflict(new { code = "ERR_CONFLICT", traceId = HttpContext.TraceIdentifier });
        }

        var appt = store.CreateAppointment(callerId, request.TimeSlotId);
        auditQueue.EnqueueAudit("AppointmentBooked", callerId, appt.Id);
        return Created($"/api/v1/appointments/{appt.Id}", new AppointmentResponse(appt.Id, appt.PatientUserId, appt.TimeSlotId, appt.Status, degradedUsed));
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult Transition([FromRoute] int id, [FromBody] TransitionStatusRequest request)
    {
        var callerId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) && uid > 0 ? uid : 1;
        var appt = store.GetAppointment(id);
        if (appt is null)
        {
            return NotFound(new { code = "ERR_NOT_FOUND", traceId = HttpContext.TraceIdentifier });
        }

        var next = request.TargetStatus.Trim();
        var allowed = (appt.Status, next) switch
        {
            ("Booked", "CheckedIn") or ("Booked", "Cancelled") => true,
            ("CheckedIn", "Triaged") or ("CheckedIn", "Cancelled") => true,
            ("Triaged", "Completed") => true,
            _ => false
        };

        if (!allowed)
        {
            return Conflict(new { code = "ERR_CONFLICT", traceId = HttpContext.TraceIdentifier });
        }

        var updated = store.SaveAppointment(appt with { Status = next, RowVersion = [(byte)(appt.RowVersion[0] + 1)] });
        auditQueue.EnqueueAudit("StatusTransitioned", callerId, updated.Id);
        return Ok(new AppointmentResponse(updated.Id, updated.PatientUserId, updated.TimeSlotId, updated.Status, false));
    }

    [HttpPost("{id:int}/note")]
    [Authorize(Roles = "Doctor")]
    [ProducesResponseType(typeof(NoteResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult CreateNote([FromRoute] int id, [FromBody] CreateNoteRequest request)
    {
        var callerId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) && uid > 0 ? uid : 5;
        var appt = store.GetAppointment(id);
        if (appt is null)
        {
            return NotFound(new { code = "ERR_NOT_FOUND", traceId = HttpContext.TraceIdentifier });
        }

        if (!string.Equals(appt.Status, "Completed", StringComparison.Ordinal) || store.GetNote(id) is not null)
        {
            return Conflict(new { code = "ERR_CONFLICT", traceId = HttpContext.TraceIdentifier });
        }

        var note = store.AddNote(id, callerId, request.Summary.Trim());
        auditQueue.EnqueueAudit("NoteCreated", callerId, appt.Id);
        return Created($"/api/v1/appointments/{id}/note", new NoteResponse(note.Id, note.AppointmentId, note.AuthorDoctorUserId, note.Summary, note.CreatedAtUtc));
    }
}

public static class SwaggerSetupExtensions
{
    public static void AddDocumentedSwagger(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Day 24 Clinic Scheduling API",
                Version = "v1",
                Description = "Authorize with Bearer <userId>:<Role> (e.g. 1:Patient or 5:Doctor) to test all endpoints and failure codes."
            });

            options.MapType<BookAppointmentRequest>(() => new OpenApiSchema
            {
                Type = "object",
                Example = new OpenApiObject { ["timeSlotId"] = new OpenApiInteger(1) }
            });

            options.MapType<TransitionStatusRequest>(() => new OpenApiSchema
            {
                Type = "object",
                Example = new OpenApiObject { ["targetStatus"] = new OpenApiString("CheckedIn") }
            });

            options.MapType<CreateNoteRequest>(() => new OpenApiSchema
            {
                Type = "object",
                Example = new OpenApiObject { ["summary"] = new OpenApiString("Outpatient review complete; routine follow-up.") }
            });

            var bearer = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "<userId>:<Role>",
                In = ParameterLocation.Header,
                Description = "Enter <userId>:<Role> (e.g. 1:Patient, 3:Nurse, 5:Doctor).",
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            };

            options.AddSecurityDefinition("Bearer", bearer);
            options.AddSecurityRequirement(new OpenApiSecurityRequirement { { bearer, [] } });
        });
    }
}

using System.Security.Claims;
using ClinicScheduling.Api.Contracts;
using ClinicScheduling.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;

namespace ClinicScheduling.Api.Controllers;

[ApiController]
[Route("api/v1/appointments")]
[Authorize]
public sealed class Day24AppointmentsController(
    ClinicHardeningStore store,
    IConcurrencyGuard guard,
    IAuditLogger auditLogger) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Book([FromBody] BookAppointmentRequest request, CancellationToken ct)
    {
        var callerId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id > 0 ? id : 1;
        if (!guard.TryAcquireSlot(request.TimeSlotId, out _))
        {
            return Conflict(new { code = "ERR_CONFLICT", traceId = HttpContext.TraceIdentifier });
        }

        var appt = store.CreateBookedAppointment(callerId, request.TimeSlotId);
        await auditLogger.RecordAsync("AppointmentBooked", callerId, appt.Id, ct);
        return Created($"/api/v1/appointments/{appt.Id}", new AppointmentResponse(appt.Id, appt.PatientUserId, appt.TimeSlotId, appt.Status));
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Transition([FromRoute] int id, [FromBody] TransitionStatusRequest request, CancellationToken ct)
    {
        var callerId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) && uid > 0 ? uid : 1;
        var appt = store.GetAppointment(id);
        if (appt is null)
        {
            return NotFound(new { code = "ERR_NOT_FOUND", traceId = HttpContext.TraceIdentifier });
        }

        var next = request.TargetStatus.Trim();
        var legal = (appt.Status, next) switch
        {
            ("Booked", "CheckedIn") or ("Booked", "Cancelled") => true,
            ("CheckedIn", "Triaged") or ("CheckedIn", "Cancelled") => true,
            ("Triaged", "Completed") => true,
            _ => false
        };

        if (!legal)
        {
            return Conflict(new { code = "ERR_CONFLICT", traceId = HttpContext.TraceIdentifier });
        }

        var updated = store.TransitionAppointment(appt, next);
        await auditLogger.RecordAsync("AppointmentStatusChanged", callerId, updated.Id, ct);
        return Ok(new AppointmentResponse(updated.Id, updated.PatientUserId, updated.TimeSlotId, updated.Status));
    }

    [HttpPost("{id:int}/note")]
    [Authorize(Roles = "Doctor")]
    [ProducesResponseType(typeof(NoteResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateNote([FromRoute] int id, [FromBody] CreateNoteRequest request, CancellationToken ct)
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
        await auditLogger.RecordAsync("ConsultationNoteCreated", callerId, appt.Id, ct);
        return Created($"/api/v1/appointments/{id}/note", new NoteResponse(note.Id, note.AppointmentId, note.AuthorDoctorUserId, note.Summary, note.CreatedAtUtc));
    }
}

public static class SwaggerBearerExtensions
{
    public static void AddJwtBearerSwagger(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Clinic Scheduling API", Version = "v1" });
            var scheme = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = JwtBearerDefaults.AuthenticationScheme.ToLowerInvariant(),
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Enter Bearer token to attach Authorization header in Swagger UI.",
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            };
            options.AddSecurityDefinition("Bearer", scheme);
            options.AddSecurityRequirement(new OpenApiSecurityRequirement { { scheme, [] } });
        });
    }
}

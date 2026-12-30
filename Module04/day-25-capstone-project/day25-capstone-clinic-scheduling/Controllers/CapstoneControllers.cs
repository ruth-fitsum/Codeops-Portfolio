using System.Security.Claims;
using System.Text.Encodings.Web;
using ClinicScheduling.Capstone.Common;
using ClinicScheduling.Capstone.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;

namespace ClinicScheduling.Capstone.Controllers;

// Supports both clinic-jwt.{userId}.{Role} and <userId>:<Role> bearer tokens for local & Swagger testing
public sealed class CapstoneBearerHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Bearer";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var header))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var raw = header.ToString();
        if (!raw.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.Fail("Bearer token required."));
        }

        var token = raw["Bearer ".Length..].Trim();
        int userId = 0;
        string role = string.Empty;

        var dotParts = token.Split('.');
        if (dotParts.Length == 3 && string.Equals(dotParts[0], "clinic-jwt", StringComparison.Ordinal) &&
            int.TryParse(dotParts[1], out var idFromDot) && idFromDot > 0)
        {
            userId = idFromDot;
            role = dotParts[2].Trim();
        }
        else
        {
            var colonParts = token.Split(':');
            if (colonParts.Length == 2 && int.TryParse(colonParts[0], out var idFromColon) && idFromColon > 0)
            {
                userId = idFromColon;
                role = colonParts[1].Trim();
            }
        }

        if (userId <= 0 || string.IsNullOrWhiteSpace(role))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid bearer token format."));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}

[ApiController]
[Route("api/v1/auth")]
[Tags("Auth")]
[Authorize]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var result = await authService.RegisterAsync(request, ct);
        return result.ToCreatedResponse(this, "/api/v1/auth/session");
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, ct);
        return result.ToResponse(this);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var result = await authService.RefreshAsync(request, ct);
        return result.ToResponse(this);
    }

    [HttpPost("logout")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
    {
        var result = await authService.LogoutAsync(request, ct);
        return result.ToResponse(this);
    }
}

[ApiController]
[Route("api/v1/slots")]
[Tags("Slots")]
[Authorize]
public sealed class SlotsController(IClinicCapstoneService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<SlotResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var result = await service.ListSlotsAsync(page, pageSize, ct);
        return result.ToResponse(this);
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ProducesResponseType(typeof(SlotResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] CreateSlotRequest request, CancellationToken ct = default)
    {
        var result = await service.CreateSlotAsync(User.GetCallerUserId(), User.GetCallerRole(), request, ct);
        return result.ToCreatedResponse(this, $"/api/v1/slots/{result.Value?.Id}");
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Doctor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken ct = default)
    {
        var result = await service.DeleteSlotAsync(id, User.GetCallerUserId(), User.GetCallerRole(), ct);
        return result.ToResponse(this, _ => NoContent());
    }
}

[ApiController]
[Route("api/v1/appointments")]
[Tags("Appointments")]
[Authorize]
public sealed class AppointmentsController(IClinicCapstoneService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AppointmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var result = await service.ListAppointmentsAsync(User.GetCallerUserId(), User.GetCallerRole(), page, pageSize, ct);
        return result.ToResponse(this);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get([FromRoute] int id, CancellationToken ct = default)
    {
        var result = await service.GetAppointmentAsync(id, User.GetCallerUserId(), User.GetCallerRole(), ct);
        return result.ToResponse(this);
    }

    [HttpPost]
    [Authorize(Roles = "Patient")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Book([FromBody] BookAppointmentRequest request, CancellationToken ct = default)
    {
        var result = await service.BookAppointmentAsync(User.GetCallerUserId(), User.GetCallerRole(), request, ct);
        return result.ToCreatedResponse(this, $"/api/v1/appointments/{result.Value?.Id}");
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> TransitionStatus([FromRoute] int id, [FromBody] TransitionStatusRequest request, CancellationToken ct = default)
    {
        var result = await service.TransitionStatusAsync(id, User.GetCallerUserId(), User.GetCallerRole(), request, ct);
        return result.ToResponse(this);
    }

    [HttpPost("{id:int}/note")]
    [Authorize(Roles = "Doctor")]
    [ProducesResponseType(typeof(NoteResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateNote([FromRoute] int id, [FromBody] CreateNoteRequest request, CancellationToken ct = default)
    {
        var result = await service.CreateNoteAsync(id, User.GetCallerUserId(), User.GetCallerRole(), request, ct);
        return result.ToCreatedResponse(this, $"/api/v1/appointments/{id}/note");
    }

    [HttpGet("{id:int}/note")]
    [ProducesResponseType(typeof(NoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetNote([FromRoute] int id, CancellationToken ct = default)
    {
        var result = await service.GetNoteAsync(id, User.GetCallerUserId(), User.GetCallerRole(), ct);
        return result.ToResponse(this);
    }
}

public static class CapstoneSwaggerExtensions
{
    public static void AddCapstoneSwagger(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Clinic Scheduling Capstone API",
                Version = "v1",
                Description = "Authorize via Bearer with <userId>:<Role> (e.g. 1:Patient or 5:Doctor) or token from /api/v1/auth/login."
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
                Example = new OpenApiObject { ["summary"] = new OpenApiString("Routine outpatient consultation completed.") }
            });

            var bearer = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT or <userId>:<Role>",
                In = ParameterLocation.Header,
                Description = "Enter Bearer token in Swagger Authorize modal.",
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            };

            options.AddSecurityDefinition("Bearer", bearer);
            options.AddSecurityRequirement(new OpenApiSecurityRequirement { { bearer, [] } });
        });
    }
}

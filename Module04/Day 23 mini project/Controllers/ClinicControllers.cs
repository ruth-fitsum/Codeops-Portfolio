using System.Security.Claims;
using System.Text.Encodings.Web;
using ClinicScheduling.Api.Common;
using ClinicScheduling.Api.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ClinicScheduling.Api.Controllers;

// Bearer handler parsing clinic-jwt.{userId}.{Role} tokens for authenticated callers
public sealed class ClinicBearerAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "ClinicBearer";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var header) ||
            !header.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var token = header.ToString()["Bearer ".Length..].Trim();
        var parts = token.Split('.');
        if (parts.Length != 3 || !string.Equals(parts[0], "clinic-jwt", StringComparison.Ordinal) ||
            !int.TryParse(parts[1], out var userId) || userId <= 0 || string.IsNullOrWhiteSpace(parts[2]))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid bearer token."));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, parts[2])
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}

[ApiController]
[Route("api/v1/auth")]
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
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, ct);
        return result.ToResponse(this);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var result = await authService.RefreshAsync(request, ct);
        return result.ToResponse(this);
    }

    [HttpPost("logout")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
    {
        var result = await authService.LogoutAsync(request, ct);
        return result.ToResponse(this);
    }
}

// No controller action accepts a userId parameter; caller identity is read from User claims.
[ApiController]
[Route("api/v1/slots")]
[Authorize]
public sealed class SlotsController(IClinicAccessService accessService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<SlotResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListSlots([FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var result = await accessService.ListSlotsAsync(page, pageSize, ct);
        return result.ToResponse(this);
    }

    [HttpPost]
    [Authorize(Roles = "Doctor")]
    [ProducesResponseType(typeof(SlotResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateSlot([FromBody] CreateSlotRequest request, CancellationToken ct = default)
    {
        var result = await accessService.CreateSlotAsync(User.GetCallerUserId(), User.GetCallerRole(), request, ct);
        return result.ToCreatedResponse(this, $"/api/v1/slots/{result.Value?.Id}");
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Doctor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteSlot([FromRoute] int id, CancellationToken ct = default)
    {
        var result = await accessService.DeleteSlotAsync(id, User.GetCallerUserId(), User.GetCallerRole(), ct);
        return result.ToResponse(this, _ => NoContent());
    }
}

[ApiController]
[Route("api/v1/appointments")]
[Authorize]
public sealed class AppointmentsController(IClinicAccessService accessService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AppointmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListAppointments([FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        var result = await accessService.ListAppointmentsAsync(User.GetCallerUserId(), User.GetCallerRole(), page, pageSize, ct);
        return result.ToResponse(this);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAppointment([FromRoute] int id, CancellationToken ct = default)
    {
        var result = await accessService.GetAppointmentAsync(id, User.GetCallerUserId(), User.GetCallerRole(), ct);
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
    public async Task<IActionResult> BookAppointment([FromBody] BookAppointmentRequest request, CancellationToken ct = default)
    {
        var result = await accessService.BookAppointmentAsync(User.GetCallerUserId(), User.GetCallerRole(), request, ct);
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
        var result = await accessService.TransitionStatusAsync(id, User.GetCallerUserId(), User.GetCallerRole(), request, ct);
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
        var result = await accessService.CreateNoteAsync(id, User.GetCallerUserId(), User.GetCallerRole(), request, ct);
        return result.ToCreatedResponse(this, $"/api/v1/appointments/{id}/note");
    }

    [HttpGet("{id:int}/note")]
    [ProducesResponseType(typeof(NoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetNote([FromRoute] int id, CancellationToken ct = default)
    {
        var result = await accessService.GetNoteAsync(id, User.GetCallerUserId(), User.GetCallerRole(), ct);
        return result.ToResponse(this);
    }
}

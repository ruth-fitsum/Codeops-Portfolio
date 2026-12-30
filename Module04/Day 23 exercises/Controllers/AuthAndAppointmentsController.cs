using System.Security.Claims;
using ClinicScheduling.Api.Common;
using ClinicScheduling.Api.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicScheduling.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthTokenResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var result = await authService.RegisterAsync(request, ct);
        return result.ToCreatedResponse(this, $"/api/v1/auth/session");
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, ct);
        return result.ToResponse(this);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
    {
        var result = await authService.RefreshAsync(request, ct);
        return result.ToResponse(this);
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
    {
        var result = await authService.LogoutAsync(request, ct);
        return result.ToResponse(this);
    }
}

// No user-id query/body/route parameter is accepted from the client; caller identity comes from claims.
[ApiController]
[Route("api/v1/appointments")]
[Authorize]
public sealed class ProtectedAppointmentsController(IAppointmentAccessService accessService) : ControllerBase
{
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAppointment([FromRoute] int id, CancellationToken ct)
    {
        var callerId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : 0;
        var callerRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var result = await accessService.GetByIdAsync(id, callerId, callerRole, ct);
        return result.ToResponse(this);
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorPayload), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CancelAppointment([FromRoute] int id, CancellationToken ct)
    {
        var callerId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : 0;
        var callerRole = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var result = await accessService.CancelAsync(id, callerId, callerRole, ct);
        return result.ToResponse(this);
    }
}

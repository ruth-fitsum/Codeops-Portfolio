using AddisEats.Api.DTOs;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

/// <summary>Handles registration, login, refresh token rotation, and logout.</summary>
[ApiController]
[Tags("Authentication")]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    /// <summary>Registers a new user with a hashed password.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<UserResponseDto> Register([FromBody] RegisterRequest request)
    {
        var result = _authService.Register(request);
        if (!result.IsSuccess)
        {
            var status = result.Error!.Code == "MOBILE_ALREADY_REGISTERED"
                ? StatusCodes.Status409Conflict
                : StatusCodes.Status400BadRequest;
            return ApiProblem.Result(HttpContext, status, result.Error.Code, "Registration failed", result.Error.Message);
        }

        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    /// <summary>Authenticates a user and returns a 15-minute access token and 14-day refresh token.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(TokenPairResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<TokenPairResponse> Login([FromBody] LoginRequest request)
    {
        var result = _authService.Login(request);
        if (!result.IsSuccess)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status401Unauthorized, result.Error!.Code,
                "Authentication failed", result.Error.Message);
        }

        return Ok(result.Value);
    }

    /// <summary>Rotates a valid refresh token and returns a new access + refresh token pair.</summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(TokenPairResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<TokenPairResponse> Refresh([FromBody] RefreshTokenRequest request)
    {
        var result = _authService.Refresh(request.RefreshToken);
        if (!result.IsSuccess)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status401Unauthorized, result.Error!.Code,
                "Token refresh failed", result.Error.Message);
        }

        return Ok(result.Value);
    }

    /// <summary>Revokes a refresh token on logout.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public IActionResult Logout([FromBody] LogoutRequest request)
    {
        var result = _authService.Logout(request.RefreshToken);
        if (!result.IsSuccess)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status401Unauthorized, result.Error!.Code,
                "Logout failed", result.Error.Message);
        }

        return NoContent();
    }
}

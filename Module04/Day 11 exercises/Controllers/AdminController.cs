using Microsoft.AspNetCore.Mvc;
using AddisEats.Api.DTOs;

namespace AddisEats.Api.Controllers;

/// <summary>Provides API-key-protected administrative endpoints.</summary>
[Tags("Administration")]
public sealed class AdminController : Controller
{
    private readonly ILogger<AdminController> _logger;

    public AdminController(ILogger<AdminController> logger) => _logger = logger;

    /// <summary>Returns the administrative dashboard welcome response.</summary>
    /// <returns>A confirmation that the API key was accepted.</returns>
    /// <response code="200">The API key was accepted and the dashboard action ran.</response>
    /// <response code="401">The API key header was missing or invalid.</response>
    /// <response code="500">An unexpected server error occurred.</response>
    [HttpGet]
    [ProducesResponseType(typeof(AdminDashboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<AdminDashboardResponse> Dashboard()
    {
        _logger.LogInformation(
            "Admin dashboard action executed; CorrelationId {CorrelationId}.",
            HttpContext.TraceIdentifier);
        return Ok(new AdminDashboardResponse("Admin dashboard reached. The API key was accepted."));
    }
}

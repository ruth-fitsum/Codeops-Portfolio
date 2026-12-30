using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AddisEats.Api.DTOs;

namespace AddisEats.Api.Controllers;

/// <summary>Provides protected administrative endpoints.</summary>
[Authorize]
[Tags("Administration")]
public sealed class AdminController : Controller
{
    private readonly ILogger<AdminController> _logger;

    public AdminController(ILogger<AdminController> logger) => _logger = logger;

    /// <summary>Returns the administrative dashboard welcome response.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(AdminDashboardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<AdminDashboardResponse> Dashboard()
    {
        _logger.LogInformation(
            "Admin dashboard action executed; CorrelationId {CorrelationId}.",
            HttpContext.TraceIdentifier);
        return Ok(new AdminDashboardResponse("Admin dashboard reached."));
    }
}

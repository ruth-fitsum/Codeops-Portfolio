using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[Tags("Admin")]
public sealed class AdminController : Controller
{
    private readonly ILogger<AdminController> _logger;

    public AdminController(ILogger<AdminController> logger) => _logger = logger;

    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public IActionResult Dashboard()
    {
        _logger.LogWarning("ADMIN CONTROLLER EXECUTED. CorrelationId: {CorrelationId}", HttpContext.TraceIdentifier);
        return Ok(new { message = "Admin dashboard reached. The API key was accepted." });
    }
}

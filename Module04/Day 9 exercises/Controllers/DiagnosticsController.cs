using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/diagnostics")]
public sealed class DiagnosticsController : ControllerBase
{
    [Authorize]
    [HttpGet("protected")]
    public IActionResult GetProtected() => Ok(new { message = "You are authenticated.", user = User.Identity?.Name });
}

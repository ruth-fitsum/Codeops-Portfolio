using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/protected")]
[Authorize]
public sealed class ProtectedController : ControllerBase
{
    private readonly IOrderAudit _audit;
    public ProtectedController(IOrderAudit audit) => _audit = audit;

    [HttpGet]
    public IActionResult Get() => Ok(new { message = "Authenticated request accepted.", audit = _audit.Status });
}

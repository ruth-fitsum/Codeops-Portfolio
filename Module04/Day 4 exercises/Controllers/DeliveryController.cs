using AddisEats.Api.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/delivery")]
public sealed class DeliveryController : ControllerBase
{
    private readonly DeliveryOptions _options;

    public DeliveryController(IOptions<DeliveryOptions> options) => _options = options.Value;

    [HttpGet("options")]
    public IActionResult GetOptions() => Ok(new
    {
        _options.FreeAboveEtb,
        _options.DefaultFeeEtb
    });
}

using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/payments")]
public sealed class PaymentsController : ControllerBase
{
    private readonly IPaymentProvider _provider;

    public PaymentsController(IPaymentProvider provider) => _provider = provider;

    [HttpPost]
    public IActionResult Create([FromQuery] decimal amountEtb)
    {
        if (amountEtb <= 0m)
            return BadRequest(new { message = "Amount must be greater than zero." });

        return Ok(new
        {
            provider = _provider.Name,
            amountEtb,
            reference = _provider.CreatePaymentReference(amountEtb)
        });
    }
}

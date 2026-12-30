using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly IRestaurantService _restaurantService;

    public OrdersController(IOrderService orderService, IRestaurantService restaurantService)
    {
        _orderService = orderService;
        _restaurantService = restaurantService;
    }

    [HttpGet("{id:int}")]
    public ActionResult<OrderDto> GetOne(int id)
    {
        var order = _orderService.GetById(id);

        if (order is null)
            return NotFound(new { message = $"Order {id} was not found." });

        return Ok(order.ToDto());
    }

    [HttpPost]
    public ActionResult<OrderDto> Create(CreateOrderRequest request)
    {
        if (_restaurantService.GetById(request.RestaurantId) is null)
            return BadRequest(new { message = "The selected restaurant does not exist." });

        var order = new Order
        {
            CustomerName = request.CustomerName,
            RestaurantId = request.RestaurantId,
            DeliveryArea = request.DeliveryArea,
            TotalEtb = request.TotalEtb,
            DeliveryInstructions = request.DeliveryInstructions,
            Status = OrderStatus.Pending
        };

        var created = _orderService.Add(order);
        var dto = created.ToDto();

        return CreatedAtAction(nameof(GetOne), new { id = created.Id }, dto);
    }
}

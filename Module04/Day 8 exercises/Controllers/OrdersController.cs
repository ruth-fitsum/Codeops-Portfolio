using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
namespace AddisEats.Api.Controllers;
[ApiController]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    private readonly IRestaurantService _restaurants;
    public OrdersController(IOrderService orders, IRestaurantService restaurants)
    { _orders = orders; _restaurants = restaurants; }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDto), 200)]
    [ProducesResponseType(typeof(ApiProblemDetails), 400)]
    [ProducesResponseType(typeof(ApiProblemDetails), 404)]
    [ProducesResponseType(typeof(ApiProblemDetails), 405)]
    [ProducesResponseType(typeof(ApiProblemDetails), 500)]
    public ActionResult<OrderDto> GetOne(int id)
    {
        var order = _orders.GetById(id);
        if (order is null)
            return ApiProblem.Result(HttpContext, 404, "ORDER_NOT_FOUND", "Order not found", $"Order {id} was not found.");
        return Ok(order.ToDto());
    }

    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), 201)]
    [ProducesResponseType(typeof(ApiProblemDetails), 400)]
    [ProducesResponseType(typeof(ApiProblemDetails), 404)]
    [ProducesResponseType(typeof(ApiProblemDetails), 415)]
    [ProducesResponseType(typeof(ApiProblemDetails), 500)]
    public ActionResult<OrderDto> Create(CreateOrderRequest request)
    {
        if (_restaurants.GetById(request.RestaurantId) is null)
            return ApiProblem.Result(HttpContext, 404, "RESTAURANT_NOT_FOUND", "Restaurant not found", "The selected restaurant does not exist.");
        var result = _orders.Place(request, _restaurants.GetById(request.RestaurantId)!);
        if (!result.IsSuccess)
        {
            var error = result.Error!;
            var status = error.Code switch
            {
                "MENU_ITEM_NOT_FOUND" => 404,
                "INVALID_QUANTITY" => 400,
                "ORDER_ITEMS_REQUIRED" or "INVALID_ORDER_TOTAL" => 400,
                _ => 400
            };
            return ApiProblem.Result(HttpContext, status, error.Code, "Order could not be placed", error.Message);
        }
        var created = result.Value!;
        return CreatedAtAction(nameof(GetOne), new { id = created.Id }, created.ToDto());
    }

    [HttpPatch("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ApiProblemDetails), 400)]
    [ProducesResponseType(typeof(ApiProblemDetails), 404)]
    [ProducesResponseType(typeof(ApiProblemDetails), 409)]
    [ProducesResponseType(typeof(ApiProblemDetails), 405)]
    [ProducesResponseType(typeof(ApiProblemDetails), 415)]
    [ProducesResponseType(typeof(ApiProblemDetails), 500)]
    public IActionResult Update(int id, UpdateOrderStatusRequest request)
    {
        var existing = _orders.GetById(id);
        if (existing is null)
            return ApiProblem.Result(HttpContext, 404, "ORDER_NOT_FOUND", "Order not found", $"Order {id} was not found.");
        if (existing.Status == OrderStatus.Delivered && request.Status == OrderStatus.Cancelled)
            return ApiProblem.Result(HttpContext, 409, "ORDER_ALREADY_DELIVERED", "Order state conflict", "A delivered order cannot be cancelled.");
        if (request.Status is null || !Enum.IsDefined(typeof(OrderStatus), request.Status.Value))
            return ApiProblem.Result(HttpContext, 400, "VALIDATION_ERROR", "Invalid order status", "The supplied order status is not supported.");
        _orders.UpdateStatus(id, request.Status.Value);
        return NoContent();
    }
}

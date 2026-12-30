using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
namespace AddisEats.Api.Controllers;
[ApiController]
[Tags("Orders")]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    private readonly IRestaurantService _restaurants;
    public OrdersController(IOrderService orders, IRestaurantService restaurants) { _orders = orders; _restaurants = restaurants; }
    /// <summary>Gets one order by its identifier.</summary>
    /// <param name="id">The order identifier.</param>
    /// <response code="200">Returns the order.</response>
    /// <response code="404">The order does not exist.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDto), 200)]
    [ProducesResponseType(typeof(ApiProblemDetails), 404)]
    public ActionResult<OrderDto> GetOne(int id)
    {
        var result = _orders.GetById(id);
        if (!result.IsSuccess) return ApiProblem.Result(HttpContext, 404, result.Error!.Code, "Order not found", result.Error.Message);
        return Ok(result.Value!.ToDto());
    }
    /// <summary>Creates an order using current menu prices and the restaurant delivery fee.</summary>
    /// <param name="request">Customer, delivery, and menu-item information.</param>
    /// <response code="201">The order was created.</response>
    /// <response code="400">The request or one of its order lines is invalid.</response>
    /// <response code="404">The restaurant or a requested menu item does not exist.</response>
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), 201)]
    [ProducesResponseType(typeof(ApiProblemDetails), 400)]
    [ProducesResponseType(typeof(ApiProblemDetails), 404)]
    public ActionResult<OrderDto> Create(CreateOrderRequest request)
    {
        var restaurant = _restaurants.GetById(request.RestaurantId);
        if (!restaurant.IsSuccess) return ApiProblem.Result(HttpContext, 404, restaurant.Error!.Code, "Restaurant not found", restaurant.Error.Message);
        var result = _orders.Place(request, restaurant.Value!);
        if (!result.IsSuccess)
        {
            var error = result.Error!;
            var status = error.Code switch { "MENU_ITEM_NOT_FOUND" => 404, "INVALID_QUANTITY" or "ORDER_ITEMS_REQUIRED" => 400, _ => 400 };
            return ApiProblem.Result(HttpContext, status, error.Code, "Order could not be placed", error.Message);
        }
        var created = result.Value!;
        return CreatedAtAction(nameof(GetOne), new { id = created.Id }, created.ToDto());
    }
    /// <summary>Changes the status of an existing order.</summary>
    /// <param name="id">The order identifier.</param>
    /// <param name="request">The requested order status.</param>
    /// <response code="204">The status was updated.</response>
    /// <response code="400">The supplied status is invalid.</response>
    /// <response code="404">The order does not exist.</response>
    /// <response code="409">The requested transition conflicts with the current order state.</response>
    [HttpPatch("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), 404)]
    [ProducesResponseType(typeof(ApiProblemDetails), 409)]
    public IActionResult Update(int id, UpdateOrderStatusRequest request)
    {
        if (request.Status is null || !Enum.IsDefined(typeof(OrderStatus), request.Status.Value))
            return ApiProblem.Result(HttpContext, 400, "VALIDATION_ERROR", "Invalid order status", "The supplied order status is not supported.");
        var result = _orders.UpdateStatus(id, request.Status.Value);
        if (!result.IsSuccess)
        {
            var status = result.Error!.Code == "ORDER_ALREADY_DELIVERED" ? 409 : 404;
            return ApiProblem.Result(HttpContext, status, result.Error.Code, "Order update failed", result.Error.Message);
        }
        return NoContent();
    }
}

using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

/// <summary>Creates, retrieves, and updates Addis Eats customer orders.</summary>
[ApiController]
[Authorize]
[Tags("Orders")]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    private readonly IRestaurantService _restaurants;

    public OrdersController(IOrderService orders, IRestaurantService restaurants)
    {
        _orders = orders;
        _restaurants = restaurants;
    }

    /// <summary>Gets one order by its identifier.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<OrderDto> GetOne(int id)
    {
        var result = _orders.GetById(id);
        if (!result.IsSuccess)
        {
            return ApiProblem.Result(
                HttpContext, StatusCodes.Status404NotFound, result.Error!.Code,
                "Order not found", result.Error.Message);
        }

        return Ok(result.Value!.ToDto());
    }

    /// <summary>Creates an order using menu prices and delivery fees calculated by the server.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<OrderDto> Create([FromBody] CreateOrderRequest request)
    {
        var restaurant = _restaurants.GetById(request.RestaurantId);
        if (!restaurant.IsSuccess)
        {
            return ApiProblem.Result(
                HttpContext, StatusCodes.Status404NotFound, restaurant.Error!.Code,
                "Restaurant not found", restaurant.Error.Message);
        }

        var result = _orders.Place(request, restaurant.Value!);
        if (!result.IsSuccess)
        {
            var error = result.Error!;
            var status = error.Code == "MENU_ITEM_NOT_FOUND"
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status400BadRequest;

            return ApiProblem.Result(
                HttpContext, status, error.Code, "Order could not be placed", error.Message);
        }

        var created = result.Value!;
        return CreatedAtAction(nameof(GetOne), new { id = created.Id }, created.ToDto());
    }

    /// <summary>Changes the status of an existing order.</summary>
    [HttpPatch("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public IActionResult Update(int id, [FromBody] UpdateOrderStatusRequest request)
    {
        if (request.Status is null || !Enum.IsDefined(typeof(OrderStatus), request.Status.Value))
        {
            return ApiProblem.Result(
                HttpContext, StatusCodes.Status400BadRequest, "VALIDATION_ERROR",
                "Invalid order status", "The supplied order status is not supported.");
        }

        var result = _orders.UpdateStatus(id, request.Status.Value);
        if (!result.IsSuccess)
        {
            var status = result.Error!.Code == "ORDER_ALREADY_DELIVERED"
                ? StatusCodes.Status409Conflict
                : StatusCodes.Status404NotFound;

            return ApiProblem.Result(
                HttpContext, status, result.Error.Code, "Order update failed", result.Error.Message);
        }

        return NoContent();
    }
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AddisEats.Api.Authorization;
using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AddisEats.Api.Controllers;

/// <summary>Creates, retrieves, and updates Addis Eats customer orders.</summary>
[ApiController]
[Authorize]
[Tags("Orders")]
[Route("api/v1/orders")]
[RequestSizeLimit(2 * 1024 * 1024)]
[EnableRateLimiting("OrdersRateLimit")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orders;
    private readonly IRestaurantService _restaurants;
    private readonly IAuthorizationService _authorizationService;

    public OrdersController(
        IOrderService orders,
        IRestaurantService restaurants,
        IAuthorizationService authorizationService)
    {
        _orders = orders;
        _restaurants = restaurants;
        _authorizationService = authorizationService;
    }

    /// <summary>Lists orders visible to the authenticated user (own orders for customers, restaurant orders for restaurants, assigned orders for couriers).</summary>
    [HttpGet]
    [Authorize(Roles = "Customer,Restaurant,Courier")]
    [ProducesResponseType(typeof(IReadOnlyList<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> ListMyOrders()
    {
        var visible = new List<OrderDto>();
        foreach (var order in _orders.GetAll())
        {
            var check = await _authorizationService.AuthorizeAsync(User, order, new OrderReadRequirement());
            if (check.Succeeded)
            {
                visible.Add(order.ToDto());
            }
        }

        return Ok(visible);
    }

    /// <summary>Gets one order by its identifier if authorized via resource handlers.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Customer,Restaurant,Courier")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<OrderDto>> GetOne(int id)
    {
        var result = _orders.GetById(id);
        if (!result.IsSuccess)
        {
            return ApiProblem.Result(
                HttpContext, StatusCodes.Status404NotFound, result.Error!.Code,
                "Order not found", result.Error.Message);
        }

        var authResult = await _authorizationService.AuthorizeAsync(User, result.Value!, new OrderReadRequirement());
        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        return Ok(result.Value!.ToDto());
    }

    /// <summary>Creates an order as an authenticated Customer using server-calculated prices.</summary>
    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status403Forbidden)]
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

        var subValue = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(subValue, out var customerId))
        {
            return Forbid();
        }

        var result = _orders.Place(request, restaurant.Value!, customerId);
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

    /// <summary>Changes the status of an existing order after resource-level permission checks.</summary>
    [HttpPatch("{id:int}")]
    [Authorize(Roles = "Customer,Restaurant,Courier")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateOrderStatusRequest request)
    {
        if (request.Status is null || !Enum.IsDefined(typeof(OrderStatus), request.Status.Value))
        {
            return ApiProblem.Result(
                HttpContext, StatusCodes.Status400BadRequest, "VALIDATION_ERROR",
                "Invalid order status", "The supplied order status is not supported.");
        }

        var existing = _orders.GetById(id);
        if (!existing.IsSuccess)
        {
            return ApiProblem.Result(
                HttpContext, StatusCodes.Status404NotFound, existing.Error!.Code,
                "Order not found", existing.Error.Message);
        }

        var authResult = await _authorizationService.AuthorizeAsync(
            User,
            (existing.Value!, request.Status.Value),
            new OrderUpdateRequirement());

        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        var actingCourierId = User.HasRole(UserRole.Courier) ? User.GetUserId() : null;
        var result = _orders.UpdateStatus(id, request.Status.Value, actingCourierId);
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

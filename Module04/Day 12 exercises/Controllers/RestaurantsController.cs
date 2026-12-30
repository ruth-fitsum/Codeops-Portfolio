using AddisEats.Api.Authorization;
using AddisEats.Api.DTOs;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

/// <summary>Searches restaurants, retrieves menus, and supports verified restaurant menu creation.</summary>
[ApiController]
[Authorize]
[Tags("Restaurants")]
[Route("api/v1/restaurants")]
public class RestaurantsController : ControllerBase
{
    private readonly IRestaurantService _service;

    public RestaurantsController(IRestaurantService service) => _service = service;

    /// <summary>Searches restaurants using optional area and pagination filters.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CollectionResponse<RestaurantDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<CollectionResponse<RestaurantDto>> GetAll([FromQuery] RestaurantQuery query)
    {
        var result = _service.Search(query);
        if (!result.IsSuccess)
        {
            return ApiProblem.Result(
                HttpContext, StatusCodes.Status400BadRequest, result.Error!.Code,
                "Restaurant search failed", result.Error.Message);
        }

        var data = result.Value;
        return Ok(CollectionResponse<RestaurantDto>.Create(
            data.Items.Select(item => item.ToDto()).ToList(), query.Page, query.Limit, data.TotalCount));
    }

    /// <summary>Gets one restaurant by its identifier.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(RestaurantDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<RestaurantDto> GetOne(int id)
    {
        var result = _service.GetById(id);
        if (!result.IsSuccess)
        {
            return ApiProblem.Result(
                HttpContext, StatusCodes.Status404NotFound, result.Error!.Code,
                "Restaurant not found", result.Error.Message);
        }

        return Ok(result.Value!.ToDto());
    }

    /// <summary>Gets a paginated menu for a restaurant.</summary>
    [HttpGet("{id:int}/menus")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CollectionResponse<MenuItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<CollectionResponse<MenuItemDto>> GetMenus(int id, [FromQuery] MenuQuery query)
    {
        var result = _service.GetMenuByRestaurantId(id, query.Page, query.Limit);
        if (!result.IsSuccess)
        {
            return ApiProblem.Result(
                HttpContext, StatusCodes.Status404NotFound, result.Error!.Code,
                "Restaurant not found", result.Error.Message);
        }

        var data = result.Value;
        return Ok(CollectionResponse<MenuItemDto>.Create(
            data.Items.Select(item => item.ToDto()).ToList(), query.Page, query.Limit, data.TotalCount));
    }

    /// <summary>Creates a menu item for a restaurant (requires Restaurant role and verified claim).</summary>
    [HttpPost("{id:int}/menus")]
    [Authorize(Roles = "Restaurant")]
    [Authorize(Policy = AddisEatsPolicies.VerifiedRestaurant)]
    [ProducesResponseType(typeof(MenuItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<MenuItemDto> CreateMenuItem(int id, [FromBody] MenuItemDto item)
    {
        var restaurant = _service.GetById(id);
        if (!restaurant.IsSuccess)
        {
            return ApiProblem.Result(
                HttpContext, StatusCodes.Status404NotFound, restaurant.Error!.Code,
                "Restaurant not found", restaurant.Error.Message);
        }

        var nextId = restaurant.Value!.MenuItems.Count == 0 ? id * 10 + 1 : restaurant.Value.MenuItems.Max(m => m.Id) + 1;
        var created = new MenuItem(nextId, item.Name, item.Category, item.Price);
        restaurant.Value.MenuItems.Add(created);
        return StatusCode(StatusCodes.Status201Created, created.ToDto());
    }
}

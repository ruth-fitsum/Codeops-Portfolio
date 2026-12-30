using AddisEats.Api.DTOs;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/restaurants")]
public class RestaurantsController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;

    public RestaurantsController(IRestaurantService restaurantService)
    {
        _restaurantService = restaurantService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<RestaurantDto>> GetAll([FromQuery] RestaurantQuery query)
    {
        if (query.Page < 1)
            return BadRequest("Page must be at least 1.");

        if (query.Limit < 1 || query.Limit > 50)
            return BadRequest("Limit must be between 1 and 50.");

        if (query.MaxFeeEtb < 0)
            return BadRequest("Maximum delivery fee cannot be negative.");

        var results = _restaurantService.Search(query)
            .Select(restaurant => restaurant.ToDto())
            .ToList();

        return Ok(results);
    }

    [HttpGet("{id:int}")]
    public ActionResult<RestaurantDto> GetOne(int id)
    {
        var restaurant = _restaurantService.GetById(id);

        if (restaurant is null)
            return NotFound(new { message = $"Restaurant {id} was not found." });

        return Ok(restaurant.ToDto());
    }

    [HttpGet("{id:int}/menu")]
    public ActionResult<IReadOnlyList<MenuItemDto>> GetMenu(int id)
    {
        var menu = _restaurantService.GetMenuByRestaurantId(id);

        if (menu is null)
            return NotFound(new { message = $"Restaurant {id} was not found." });

        return Ok(menu.Select(item => item.ToDto()).ToList());
    }
}

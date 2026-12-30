using AddisEats.Api.DTOs;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
namespace AddisEats.Api.Controllers;
[ApiController]
[Route("api/v1/restaurants")]
public class RestaurantsController : ControllerBase
{
    private readonly IRestaurantService _service;
    public RestaurantsController(IRestaurantService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(CollectionResponse<RestaurantDto>), 200)]
    [ProducesResponseType(typeof(ApiProblemDetails), 400)]
    [ProducesResponseType(typeof(ApiProblemDetails), 405)]
    [ProducesResponseType(typeof(ApiProblemDetails), 500)]
    public ActionResult<CollectionResponse<RestaurantDto>> GetAll([FromQuery] RestaurantQuery query)
    {
        var result = _service.Search(query);
        return Ok(CollectionResponse<RestaurantDto>.Create(
            result.Items.Select(x => x.ToDto()).ToList(), query.Page, query.Limit, result.TotalCount));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RestaurantDto), 200)]
    [ProducesResponseType(typeof(ApiProblemDetails), 400)]
    [ProducesResponseType(typeof(ApiProblemDetails), 404)]
    [ProducesResponseType(typeof(ApiProblemDetails), 405)]
    [ProducesResponseType(typeof(ApiProblemDetails), 500)]
    public ActionResult<RestaurantDto> GetOne(int id)
    {
        var restaurant = _service.GetById(id);
        if (restaurant is null)
            return ApiProblem.Result(HttpContext, 404, "RESTAURANT_NOT_FOUND", "Restaurant not found", $"Restaurant {id} was not found.");
        return Ok(restaurant.ToDto());
    }

    [HttpGet("{id:int}/menus")]
    [ProducesResponseType(typeof(CollectionResponse<MenuItemDto>), 200)]
    [ProducesResponseType(typeof(ApiProblemDetails), 400)]
    [ProducesResponseType(typeof(ApiProblemDetails), 404)]
    [ProducesResponseType(typeof(ApiProblemDetails), 405)]
    [ProducesResponseType(typeof(ApiProblemDetails), 500)]
    public ActionResult<CollectionResponse<MenuItemDto>> GetMenus(int id, [FromQuery] MenuQuery query)
    {
        var result = _service.GetMenuByRestaurantId(id, query.Page, query.Limit);
        if (result is null)
            return ApiProblem.Result(HttpContext, 404, "RESTAURANT_NOT_FOUND", "Restaurant not found", $"Restaurant {id} was not found.");
        return Ok(CollectionResponse<MenuItemDto>.Create(
            result.Value.Items.Select(x => x.ToDto()).ToList(), query.Page, query.Limit, result.Value.TotalCount));
    }
}

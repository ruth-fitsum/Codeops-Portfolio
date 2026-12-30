using AddisEats.Api.DTOs;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
namespace AddisEats.Api.Controllers;
[ApiController]
[Tags("Restaurants")]
[Route("api/v1/restaurants")]
public class RestaurantsController : ControllerBase
{
    private readonly IRestaurantService _service;
    public RestaurantsController(IRestaurantService service) => _service = service;
    [HttpGet]
    [ProducesResponseType(typeof(CollectionResponse<RestaurantDto>), 200)]
    [ProducesResponseType(typeof(ApiProblemDetails), 400)]
    public ActionResult<CollectionResponse<RestaurantDto>> GetAll([FromQuery] RestaurantQuery query)
    {
        var result = _service.Search(query);
        if (!result.IsSuccess) return ApiProblem.Result(HttpContext, 400, result.Error!.Code, "Restaurant search failed", result.Error.Message);
        var data = result.Value;
        return Ok(CollectionResponse<RestaurantDto>.Create(data.Items.Select(x => x.ToDto()).ToList(), query.Page, query.Limit, data.TotalCount));
    }
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RestaurantDto), 200)]
    [ProducesResponseType(typeof(ApiProblemDetails), 404)]
    public ActionResult<RestaurantDto> GetOne(int id)
    {
        var result = _service.GetById(id);
        if (!result.IsSuccess) return ApiProblem.Result(HttpContext, 404, result.Error!.Code, "Restaurant not found", result.Error.Message);
        return Ok(result.Value!.ToDto());
    }
    [HttpGet("{id:int}/menus")]
    [ProducesResponseType(typeof(CollectionResponse<MenuItemDto>), 200)]
    [ProducesResponseType(typeof(ApiProblemDetails), 404)]
    public ActionResult<CollectionResponse<MenuItemDto>> GetMenus(int id, [FromQuery] MenuQuery query)
    {
        var result = _service.GetMenuByRestaurantId(id, query.Page, query.Limit);
        if (!result.IsSuccess) return ApiProblem.Result(HttpContext, 404, result.Error!.Code, "Restaurant not found", result.Error.Message);
        var data = result.Value;
        return Ok(CollectionResponse<MenuItemDto>.Create(data.Items.Select(x => x.ToDto()).ToList(), query.Page, query.Limit, data.TotalCount));
    }
}

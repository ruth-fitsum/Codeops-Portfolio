using AddisEats.Api.DTOs;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
namespace AddisEats.Api.Controllers;
[ApiController]
[Route("api/v1/restaurants")]
public class RestaurantsController : ControllerBase {
 private readonly IRestaurantService _service;
 public RestaurantsController(IRestaurantService service)=>_service=service;
 [HttpGet]
 [ProducesResponseType(typeof(CollectionResponse<RestaurantDto>),200)]
 [ProducesResponseType(400)]
 public ActionResult<CollectionResponse<RestaurantDto>> GetAll([FromQuery] RestaurantQuery query) {
  if(query.Page<1)return BadRequest("Page must be at least 1.");
  if(query.Limit<1||query.Limit>50)return BadRequest("Limit must be between 1 and 50.");
  if(query.MaxFeeEtb<0)return BadRequest("MaxFeeEtb cannot be negative.");
  var result=_service.Search(query);
  return Ok(CollectionResponse<RestaurantDto>.Create(result.Items.Select(x=>x.ToDto()).ToList(),query.Page,query.Limit,result.TotalCount));
 }
 [HttpGet("{id:int}")]
 [ProducesResponseType(typeof(RestaurantDto),200)]
 [ProducesResponseType(404)]
 public ActionResult<RestaurantDto> GetOne(int id) {
  var r=_service.GetById(id); return r is null?NotFound(new {message=$"Restaurant {id} was not found."}):Ok(r.ToDto());
 }
 [HttpGet("{id:int}/menu")]
 [ProducesResponseType(typeof(CollectionResponse<MenuItemDto>),200)]
 [ProducesResponseType(404)]
 [ProducesResponseType(400)]
 public ActionResult<CollectionResponse<MenuItemDto>> GetMenu(int id,[FromQuery]int page=1,[FromQuery]int limit=20) {
  if(page<1||limit<1||limit>100)return BadRequest("Invalid page or limit.");
  var result=_service.GetMenuByRestaurantId(id,page,limit);
  if(result is null)return NotFound(new {message=$"Restaurant {id} was not found."});
  return Ok(CollectionResponse<MenuItemDto>.Create(result.Value.Items.Select(x=>x.ToDto()).ToList(),page,limit,result.Value.TotalCount));
 }
}

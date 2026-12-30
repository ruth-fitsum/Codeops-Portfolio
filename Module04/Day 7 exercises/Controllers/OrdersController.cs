using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
namespace AddisEats.Api.Controllers;
[ApiController]
[Route("api/v1/orders")]
public class OrdersController : ControllerBase {
 private readonly IOrderService _orders;
 private readonly IRestaurantService _restaurants;
 public OrdersController(IOrderService orders,IRestaurantService restaurants){_orders=orders;_restaurants=restaurants;}
 [HttpGet("{id:int}")]
 [ProducesResponseType(typeof(OrderDto),200)]
 [ProducesResponseType(404)]
 public ActionResult<OrderDto> GetOne(int id) {
  var order=_orders.GetById(id); return order is null?NotFound(new {message=$"Order {id} was not found."}):Ok(order.ToDto());
 }
 [HttpPost]
 [ProducesResponseType(typeof(OrderDto),201)]
 [ProducesResponseType(400)]
 public ActionResult<OrderDto> Create(CreateOrderRequest request) {
  if(_restaurants.GetById(request.RestaurantId) is null)return BadRequest(new {message="The selected restaurant does not exist."});
  var order=new Order {CustomerName=request.CustomerName,RestaurantId=request.RestaurantId,DeliveryArea=request.DeliveryArea,TotalEtb=request.TotalEtb,DeliveryInstructions=request.DeliveryInstructions};
  var created=_orders.Add(order);
  return CreatedAtAction(nameof(GetOne),new {id=created.Id},created.ToDto());
 }
 [HttpPatch("{id:int}/status")]
 [ProducesResponseType(typeof(OrderDto),200)]
 [ProducesResponseType(400)]
 [ProducesResponseType(404)]
 public ActionResult<OrderDto> UpdateStatus(int id,UpdateOrderStatusRequest request) {
  if(!Enum.IsDefined(typeof(OrderStatus),request.Status))return BadRequest(new {message="Invalid order status."});
  var updated=_orders.UpdateStatus(id,request.Status);
  return updated is null?NotFound(new {message=$"Order {id} was not found."}):Ok(updated.ToDto());
 }
}

using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
namespace AddisEats.Api.Services;
public interface IOrderService
{
    Result<Order> GetById(int id);
    Result<Order> Place(CreateOrderRequest request, Restaurant restaurant);
    Result<Order> UpdateStatus(int id, OrderStatus status);
}

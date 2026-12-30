using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
namespace AddisEats.Api.Services;
public interface IOrderService
{
    IReadOnlyList<Order> GetAll();
    Result<Order> GetById(int id);
    Result<Order> Place(CreateOrderRequest request, Restaurant restaurant, int customerId = 1);
    Result<Order> UpdateStatus(int id, OrderStatus status, int? actingCourierId = null);
}

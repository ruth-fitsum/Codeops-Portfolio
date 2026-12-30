using AddisEats.Api.Models;
namespace AddisEats.Api.Services;
public class OrderService : IOrderService {
 private readonly List<Order> _orders = [new Order { Id=1, CustomerName="Abel", RestaurantId=1, DeliveryArea="Bole", TotalEtb=500m, Status=OrderStatus.Confirmed }];
 private int _nextId=2;
 public Order? GetById(int id)=>_orders.FirstOrDefault(o=>o.Id==id);
 public Order Add(Order order) { order.Id=_nextId++; order.Status=OrderStatus.Pending; _orders.Add(order); return order; }
 public Order? UpdateStatus(int id,OrderStatus status) { var order=GetById(id); if(order is null)return null; order.Status=status; return order; }
}

using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using System.ComponentModel.DataAnnotations;
namespace AddisEats.Api.Services;
public class OrderService : IOrderService
{
    private readonly List<Order> _orders = [new Order { Id = 1, CustomerName = "Abel", CustomerMobile = "0912345678", RestaurantId = 1, DeliveryArea = "Bole", TotalEtb = 500m, Status = OrderStatus.Confirmed }];
    private int _nextId = 2;
    public Result<Order> GetById(int id)
    {
        var order = _orders.FirstOrDefault(o => o.Id == id);
        return order is null ? Result<Order>.Failure("ORDER_NOT_FOUND", $"Order {id} was not found.") : Result<Order>.Success(order);
    }
    public Result<Order> Place(CreateOrderRequest request, Restaurant restaurant)
    {
        if (request.Items.Count == 0) return Result<Order>.Failure("ORDER_ITEMS_REQUIRED", "An order must contain at least one menu item.");
        var lines = new List<(MenuItem Item, int Quantity)>();
        foreach (var line in request.Items)
        {
            if (line.Quantity is < 1 or > 50) return Result<Order>.Failure("INVALID_QUANTITY", "Each item quantity must be between 1 and 50.");
            var item = restaurant.MenuItems.FirstOrDefault(m => m.Id == line.MenuItemId);
            if (item is null) return Result<Order>.Failure("MENU_ITEM_NOT_FOUND", $"Menu item {line.MenuItemId} was not found at this restaurant.");
            lines.Add((item, line.Quantity));
        }
        var total = decimal.Round(lines.Sum(x => x.Item.Price * x.Quantity) + restaurant.DeliveryFee, 2);
        var order = new Order { Id = _nextId++, CustomerName = request.CustomerName, CustomerMobile = request.CustomerMobile,
            RestaurantId = restaurant.Id, DeliveryArea = request.DeliveryArea, TotalEtb = total,
            Status = OrderStatus.Pending, DeliveryInstructions = request.DeliveryInstructions };
        var amountValidation = new List<ValidationResult>();
        var amountIsValid = Validator.TryValidateProperty(order.TotalEtb, new ValidationContext(order) { MemberName = nameof(Order.TotalEtb) }, amountValidation);
        if (!amountIsValid) throw new InvalidOperationException("Server-calculated order total failed its ETB invariant.");
        _orders.Add(order);
        return Result<Order>.Success(order);
    }
    public Result<Order> UpdateStatus(int id, OrderStatus status)
    {
        var order = _orders.FirstOrDefault(o => o.Id == id);
        if (order is null) return Result<Order>.Failure("ORDER_NOT_FOUND", $"Order {id} was not found.");
        if (order.Status == OrderStatus.Delivered && status == OrderStatus.Cancelled)
            return Result<Order>.Failure("ORDER_ALREADY_DELIVERED", "A delivered order cannot be cancelled.");
        order.Status = status;
        return Result<Order>.Success(order);
    }
}

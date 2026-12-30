using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
namespace AddisEats.Api.Services;

public class OrderService : IOrderService
{
    private readonly List<Order> _orders = [new Order { Id = 1, CustomerName = "Abel", RestaurantId = 1, DeliveryArea = "Bole", TotalEtb = 500m, Status = OrderStatus.Confirmed }];
    private int _nextId = 2;

    public Order? GetById(int id) => _orders.FirstOrDefault(o => o.Id == id);

    public Result<Order> Place(CreateOrderRequest request, Restaurant restaurant)
    {
        if (request.Items.Count == 0)
            return Result<Order>.Failure("ORDER_ITEMS_REQUIRED", "An order must contain at least one menu item.");

        var lines = new List<(MenuItem Item, int Quantity)>();
        foreach (var requestedLine in request.Items)
        {
            if (requestedLine.Quantity <= 0 || requestedLine.Quantity > 50)
                return Result<Order>.Failure("INVALID_QUANTITY", "Each item quantity must be between 1 and 50.");
            var menuItem = restaurant.MenuItems.FirstOrDefault(m => m.Id == requestedLine.MenuItemId);
            if (menuItem is null)
                return Result<Order>.Failure("MENU_ITEM_NOT_FOUND", $"Menu item {requestedLine.MenuItemId} was not found at this restaurant.");
            lines.Add((menuItem, requestedLine.Quantity));
        }

        var total = lines.Sum(line => line.Item.Price * line.Quantity) + restaurant.DeliveryFee;
        if (total <= 0)
            return Result<Order>.Failure("INVALID_ORDER_TOTAL", "The calculated order total must be greater than zero.");

        var order = new Order
        {
            Id = _nextId++, CustomerName = request.CustomerName,
            RestaurantId = restaurant.Id, DeliveryArea = request.DeliveryArea,
            TotalEtb = decimal.Round(total, 2), Status = OrderStatus.Pending,
            DeliveryInstructions = request.DeliveryInstructions
        };
        _orders.Add(order);
        return Result<Order>.Success(order);
    }

    public Order? UpdateStatus(int id, OrderStatus status)
    {
        var order = GetById(id);
        if (order is null) return null;
        order.Status = status;
        return order;
    }
}

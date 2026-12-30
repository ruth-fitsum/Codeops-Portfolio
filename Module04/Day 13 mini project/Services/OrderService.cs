using System.ComponentModel.DataAnnotations;
using AddisEats.Api.DTOs;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed class OrderService : IOrderService
{
    private readonly ILogger<OrderService> _logger;
    private readonly List<Order> _orders =
    [
        new Order
        {
            Id = 1,
            CustomerId = 1,
            CustomerName = "Example Customer",
            CustomerMobile = "0911000000",
            RestaurantId = 1,
            CourierId = 3,
            DeliveryArea = "Bole",
            TotalEtb = 500m,
            Status = OrderStatus.Confirmed
        }
    ];
    private int _nextId = 2;

    public OrderService(ILogger<OrderService> logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<Order> GetAll() => _orders.ToList();

    public Result<Order> GetById(int id)
    {
        _logger.LogDebug("Looking up order {OrderId}.", id);
        var order = _orders.FirstOrDefault(item => item.Id == id);

        if (order is null)
        {
            _logger.LogWarning("Order {OrderId} was not found.", id);
            return Result<Order>.Failure("ORDER_NOT_FOUND", $"Order {id} was not found.");
        }

        _logger.LogInformation("Order {OrderId} was retrieved.", id);
        return Result<Order>.Success(order);
    }

    public Result<Order> Place(CreateOrderRequest request, Restaurant restaurant, int customerId = 1)
    {
        _logger.LogDebug(
            "Starting order creation for restaurant {RestaurantId} with {ItemCount} item line(s).",
            restaurant.Id,
            request.Items.Count);

        if (request.Items.Count == 0)
        {
            _logger.LogWarning("Order creation rejected for restaurant {RestaurantId}: no items supplied.", restaurant.Id);
            return Result<Order>.Failure("ORDER_ITEMS_REQUIRED", "An order must contain at least one menu item.");
        }

        var lines = new List<(MenuItem Item, int Quantity)>();
        foreach (var line in request.Items)
        {
            if (line.Quantity is < 1 or > 50)
            {
                _logger.LogWarning(
                    "Order creation rejected for restaurant {RestaurantId}: invalid quantity {Quantity}.",
                    restaurant.Id,
                    line.Quantity);
                return Result<Order>.Failure("INVALID_QUANTITY", "Each item quantity must be between 1 and 50.");
            }

            var item = restaurant.MenuItems.FirstOrDefault(menuItem => menuItem.Id == line.MenuItemId);
            if (item is null)
            {
                _logger.LogWarning(
                    "Order creation rejected: menu item {MenuItemId} was not found at restaurant {RestaurantId}.",
                    line.MenuItemId,
                    restaurant.Id);
                return Result<Order>.Failure(
                    "MENU_ITEM_NOT_FOUND",
                    $"Menu item {line.MenuItemId} was not found at this restaurant.");
            }

            lines.Add((item, line.Quantity));
        }

        var total = decimal.Round(
            lines.Sum(line => line.Item.Price * line.Quantity) + restaurant.DeliveryFee,
            2);

        var order = new Order
        {
            Id = _nextId++,
            CustomerId = customerId,
            CustomerName = request.CustomerName,
            CustomerMobile = request.CustomerMobile,
            RestaurantId = restaurant.Id,
            DeliveryArea = request.DeliveryArea,
            TotalEtb = total,
            Status = OrderStatus.Pending,
            DeliveryInstructions = request.DeliveryInstructions
        };

        var amountValidation = new List<ValidationResult>();
        var amountIsValid = Validator.TryValidateProperty(
            order.TotalEtb,
            new ValidationContext(order) { MemberName = nameof(Order.TotalEtb) },
            amountValidation);

        if (!amountIsValid)
        {
            _logger.LogError(
                "Server-calculated total failed validation for restaurant {RestaurantId}.",
                restaurant.Id);
            throw new InvalidOperationException("Server-calculated order total failed its ETB invariant.");
        }

        _orders.Add(order);
        _logger.LogInformation(
            "Created order {OrderId} for restaurant {RestaurantId} with {ItemCount} item line(s).",
            order.Id,
            restaurant.Id,
            lines.Count);

        return Result<Order>.Success(order);
    }

    public Result<Order> UpdateStatus(int id, OrderStatus status, int? actingCourierId = null)
    {
        _logger.LogDebug("Updating order {OrderId} to status {OrderStatus}.", id, status);
        var order = _orders.FirstOrDefault(item => item.Id == id);

        if (order is null)
        {
            _logger.LogWarning("Cannot update missing order {OrderId}.", id);
            return Result<Order>.Failure("ORDER_NOT_FOUND", $"Order {id} was not found.");
        }

        if (order.Status == OrderStatus.Delivered && status == OrderStatus.Cancelled)
        {
            _logger.LogWarning("Rejected cancellation of delivered order {OrderId}.", id);
            return Result<Order>.Failure(
                "ORDER_ALREADY_DELIVERED",
                "A delivered order cannot be cancelled.");
        }

        if (actingCourierId.HasValue && order.CourierId is null && status == OrderStatus.OutForDelivery)
        {
            order.CourierId = actingCourierId.Value;
        }

        order.Status = status;
        _logger.LogInformation("Updated order {OrderId} to status {OrderStatus}.", id, status);
        return Result<Order>.Success(order);
    }
}

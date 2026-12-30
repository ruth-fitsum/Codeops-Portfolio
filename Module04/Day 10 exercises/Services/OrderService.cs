using System.ComponentModel.DataAnnotations;
using AddisEats.Api.DTOs;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed class OrderService : IOrderService
{
    private readonly List<Order> _orders =
    [
        new Order
        {
            Id = 1,
            CustomerName = "Abel",
            CustomerMobile = "0912345678",
            RestaurantId = 1,
            DeliveryArea = "Bole",
            TotalEtb = 500m,
            Status = OrderStatus.Confirmed
        }
    ];

    private readonly ILogger<OrderService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private int _nextId = 2;

    public OrderService(ILogger<OrderService> logger, IHttpContextAccessor httpContextAccessor)
    {
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    private string CorrelationId => _httpContextAccessor.HttpContext?.TraceIdentifier ?? "background";

    public Result<Order> GetById(int id)
    {
        var order = _orders.FirstOrDefault(o => o.Id == id);
        if (order is null)
        {
            _logger.LogWarning("Order {OrderId} was not found. CorrelationId: {CorrelationId}", id, CorrelationId);
            return Result<Order>.Failure("ORDER_NOT_FOUND", $"Order {id} was not found.");
        }

        _logger.LogDebug("Retrieved order {OrderId}. CorrelationId: {CorrelationId}", id, CorrelationId);
        return Result<Order>.Success(order);
    }

    public Result<Order> Place(CreateOrderRequest request, Restaurant restaurant)
    {
        if (request.Items.Count == 0)
        {
            _logger.LogWarning("Order creation rejected because no items were supplied. RestaurantId: {RestaurantId}; CorrelationId: {CorrelationId}", restaurant.Id, CorrelationId);
            return Result<Order>.Failure("ORDER_ITEMS_REQUIRED", "An order must contain at least one menu item.");
        }

        var lines = new List<(MenuItem Item, int Quantity)>();
        foreach (var line in request.Items)
        {
            if (line.Quantity is < 1 or > 50)
            {
                _logger.LogWarning("Order creation rejected because quantity was outside the allowed range. MenuItemId: {MenuItemId}; CorrelationId: {CorrelationId}", line.MenuItemId, CorrelationId);
                return Result<Order>.Failure("INVALID_QUANTITY", "Each item quantity must be between 1 and 50.");
            }

            var item = restaurant.MenuItems.FirstOrDefault(m => m.Id == line.MenuItemId);
            if (item is null)
            {
                _logger.LogWarning("Order creation rejected because a menu item was not found. MenuItemId: {MenuItemId}; RestaurantId: {RestaurantId}; CorrelationId: {CorrelationId}", line.MenuItemId, restaurant.Id, CorrelationId);
                return Result<Order>.Failure("MENU_ITEM_NOT_FOUND", $"Menu item {line.MenuItemId} was not found at this restaurant.");
            }

            lines.Add((item, line.Quantity));
        }

        var total = decimal.Round(lines.Sum(x => x.Item.Price * x.Quantity) + restaurant.DeliveryFee, 2);
        var order = new Order
        {
            Id = _nextId++,
            CustomerName = request.CustomerName,
            CustomerMobile = request.CustomerMobile,
            RestaurantId = restaurant.Id,
            DeliveryArea = request.DeliveryArea,
            TotalEtb = total,
            Status = OrderStatus.Pending,
            DeliveryInstructions = request.DeliveryInstructions
        };

        var amountValidation = new List<ValidationResult>();
        var amountIsValid = Validator.TryValidateProperty(order.TotalEtb,
            new ValidationContext(order) { MemberName = nameof(Order.TotalEtb) }, amountValidation);
        if (!amountIsValid)
        {
            _logger.LogError("Server-calculated order total violated the ETB invariant. RestaurantId: {RestaurantId}; CorrelationId: {CorrelationId}", restaurant.Id, CorrelationId);
            throw new InvalidOperationException("Server-calculated order total failed its ETB invariant.");
        }

        _orders.Add(order);
        _logger.LogInformation("Created order {OrderId} for restaurant {RestaurantId} with {ItemCount} item lines. CorrelationId: {CorrelationId}",
            order.Id, restaurant.Id, lines.Count, CorrelationId);
        return Result<Order>.Success(order);
    }

    public Result<Order> UpdateStatus(int id, OrderStatus status)
    {
        var order = _orders.FirstOrDefault(o => o.Id == id);
        if (order is null)
        {
            _logger.LogWarning("Order status update rejected because order was not found. OrderId: {OrderId}; CorrelationId: {CorrelationId}", id, CorrelationId);
            return Result<Order>.Failure("ORDER_NOT_FOUND", $"Order {id} was not found.");
        }

        if (order.Status == OrderStatus.Delivered && status == OrderStatus.Cancelled)
        {
            _logger.LogWarning("Order status update rejected by business rule. OrderId: {OrderId}; RequestedStatus: {RequestedStatus}; CorrelationId: {CorrelationId}", id, status, CorrelationId);
            return Result<Order>.Failure("ORDER_ALREADY_DELIVERED", "A delivered order cannot be cancelled.");
        }

        var previousStatus = order.Status;
        order.Status = status;
        _logger.LogInformation("Updated order {OrderId} status from {PreviousStatus} to {NewStatus}. CorrelationId: {CorrelationId}",
            id, previousStatus, status, CorrelationId);
        return Result<Order>.Success(order);
    }
}

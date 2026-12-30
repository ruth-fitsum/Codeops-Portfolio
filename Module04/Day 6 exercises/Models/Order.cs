namespace AddisEats.Api.Models;

public enum OrderStatus
{
    Pending,
    Confirmed,
    Preparing,
    OutForDelivery,
    Delivered,
    Cancelled
}

public class Order
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int RestaurantId { get; set; }
    public string DeliveryArea { get; set; } = string.Empty;
    public decimal TotalEtb { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public string? DeliveryInstructions { get; set; }
}

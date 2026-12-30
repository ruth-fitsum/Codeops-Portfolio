using AddisEats.Api.Models;
using System.ComponentModel.DataAnnotations;
namespace AddisEats.Api.DTOs;
public record OrderDto(int Id, string CustomerName, int RestaurantId, string DeliveryArea, decimal TotalEtb, OrderStatus Status, string? DeliveryInstructions);
public class CreateOrderRequest
{
    [Required, StringLength(100, MinimumLength = 2)] public string CustomerName { get; set; } = "";
    [Range(1, int.MaxValue)] public int RestaurantId { get; set; }
    [Required, StringLength(80, MinimumLength = 2)] public string DeliveryArea { get; set; } = "";
    [Range(typeof(decimal), "0.01", "1000000")] public decimal TotalEtb { get; set; }
    public string? DeliveryInstructions { get; set; }
}
public class UpdateOrderStatusRequest
{
    [Required, EnumDataType(typeof(OrderStatus))] public OrderStatus? Status { get; set; }
}

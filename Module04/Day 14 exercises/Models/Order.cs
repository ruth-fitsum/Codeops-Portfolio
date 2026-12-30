using AddisEats.Api.Attributes;
using System.ComponentModel.DataAnnotations;
namespace AddisEats.Api.Models;
public enum OrderStatus { Pending, Confirmed, Preparing, OutForDelivery, Delivered, Cancelled }
public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerMobile { get; set; } = "";
    public int RestaurantId { get; set; }
    public int? CourierId { get; set; }
    public string DeliveryArea { get; set; } = "";
    [EtbAmount(ErrorMessage = "Calculated order total must be positive and have no more than two decimal places.")]
    public decimal TotalEtb { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public string? DeliveryInstructions { get; set; }
    public string? DeliveryConfirmationFileName { get; set; }
    public string? DeliveryConfirmationOriginalName { get; set; }
    public string? DeliveryConfirmationContentType { get; set; }
}

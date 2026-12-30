using AddisEats.Api.Attributes;
using AddisEats.Api.Models;
using System.ComponentModel.DataAnnotations;
namespace AddisEats.Api.DTOs;

public record OrderDto(int Id, string CustomerName, int RestaurantId, string DeliveryArea, decimal TotalEtb, OrderStatus Status, string? DeliveryInstructions);
public record OrderLineRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Menu item ID must be a positive whole number.")]
    public int MenuItemId { get; init; }
    [Range(1, 50, ErrorMessage = "Quantity must be between 1 and 50.")]
    public int Quantity { get; init; }
}
public class CreateOrderRequest : IValidatableObject
{
    [Required(ErrorMessage = "Customer name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Customer name must contain between 2 and 100 characters.")]
    public string CustomerName { get; set; } = "";

    [Required(ErrorMessage = "Restaurant ID is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Restaurant ID must be a positive whole number.")]
    public int RestaurantId { get; set; }

    [Required(ErrorMessage = "Delivery area is required.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Delivery area must contain between 2 and 80 characters.")]
    public string DeliveryArea { get; set; } = "";

    [Required(ErrorMessage = "At least one menu item is required.")]
    [MinLength(1, ErrorMessage = "An order must contain at least one menu item.")]
    public List<OrderLineRequest> Items { get; set; } = [];

    [StringLength(250, ErrorMessage = "Delivery instructions cannot exceed 250 characters.")]
    public string? DeliveryInstructions { get; set; }

    [EthiopianMobile]
    public string? CustomerMobile { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.Equals(DeliveryArea, "Other", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(DeliveryInstructions))
            yield return new ValidationResult("Delivery instructions are required when the delivery area is Other.", [nameof(DeliveryInstructions), nameof(DeliveryArea)]);
    }
}
public class UpdateOrderStatusRequest
{
    [Required(ErrorMessage = "Order status is required.")]
    [EnumDataType(typeof(OrderStatus), ErrorMessage = "Select a supported order status.")]
    public OrderStatus? Status { get; set; }
}

public sealed class EtbAmountValidationExample
{
    [Required(ErrorMessage = "ETB amount is required.")]
    [EtbAmount]
    public decimal? Amount { get; set; }
}

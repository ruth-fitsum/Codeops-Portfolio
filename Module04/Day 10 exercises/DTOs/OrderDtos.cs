using AddisEats.Api.Attributes;
using AddisEats.Api.Models;
using System.ComponentModel.DataAnnotations;
namespace AddisEats.Api.DTOs;
public record OrderDto(int Id, string CustomerName, int RestaurantId, string DeliveryArea, decimal TotalEtb, OrderStatus Status, string? DeliveryInstructions);
public record OrderLineRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Menu item ID must be a positive whole number.")]
    public int MenuItemId { get; init; }
    [Range(0, int.MaxValue, ErrorMessage = "Quantity must be a non-negative whole number; the maximum order quantity is 50.")]
    public int Quantity { get; init; }
}
/// <summary>Data required to place a new Addis Eats order.</summary>
/// <remarks>The server calculates the order total from current menu prices and delivery fee; clients must not submit a total.</remarks>
/// <example>
/// {
///   "customerName": "Sara Bekele",
///   "customerMobile": "0912345678",
///   "restaurantId": 1,
///   "deliveryArea": "Bole",
///   "items": [ { "menuItemId": 11, "quantity": 2 } ],
///   "deliveryInstructions": "Call on arrival"
/// }
/// </example>
public class CreateOrderRequest : IValidatableObject
{
    /// <summary>Customer display name. Never write this value to application logs.</summary>
    /// <example>Sara Bekele</example>
    [Required(ErrorMessage = "Customer name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Customer name must contain between 2 and 100 characters.")]
    public string CustomerName { get; set; } = "";
    /// <summary>Identifier of the restaurant receiving the order.</summary>
    /// <example>1</example>
    [Required(ErrorMessage = "Restaurant ID is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Restaurant ID must be a positive whole number.")]
    public int RestaurantId { get; set; }
    /// <summary>Delivery area within the restaurant service region.</summary>
    /// <example>Bole</example>
    [Required(ErrorMessage = "Delivery area is required.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Delivery area must contain between 2 and 80 characters.")]
    public string DeliveryArea { get; set; } = "";
    /// <summary>Menu item identifiers and requested quantities.</summary>
    /// <example>[ { "menuItemId": 11, "quantity": 2 } ]</example>
    [Required(ErrorMessage = "At least one menu item is required.")]
    public List<OrderLineRequest> Items { get; set; } = [];
    /// <summary>Optional delivery notes. Avoid including sensitive information.</summary>
    /// <example>Call on arrival</example>
    [StringLength(250, ErrorMessage = "Delivery instructions cannot exceed 250 characters.")]
    [MinLength(1, ErrorMessage = "Delivery instructions cannot be an empty string.")]
    public string? DeliveryInstructions { get; set; }
    /// <summary>Customer mobile number in a supported Ethiopian format.</summary>
    /// <example>0912345678</example>
    [Required(ErrorMessage = "Customer mobile number is required.")]
    [EthiopianMobile(ErrorMessage = "Enter a valid Ethiopian mobile number using 09, 07, +2519, +2517, 002519 or 002517 format.")]
    public string CustomerMobile { get; set; } = "";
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

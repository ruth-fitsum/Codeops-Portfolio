using AddisEats.Api.Attributes;
using AddisEats.Api.Models;
using System.ComponentModel.DataAnnotations;
namespace AddisEats.Api.DTOs;
/// <summary>Public order information. Customer contact details are deliberately excluded.</summary>
/// <param name="Id">Order identifier; example 1.</param>
/// <param name="CustomerName">Synthetic customer display example; Example Customer.</param>
/// <param name="RestaurantId">Restaurant identifier; example 1.</param>
/// <param name="DeliveryArea">Addis Ababa delivery area; example Bole.</param>
/// <param name="TotalEtb">Server-calculated total in ETB; example 545.00.</param>
/// <param name="Status">Order status; example Confirmed.</param>
/// <param name="DeliveryInstructions">Synthetic delivery example; Please leave the order at reception.</param>
public record OrderDto(int Id, string CustomerName, int RestaurantId, string DeliveryArea, decimal TotalEtb, OrderStatus Status, string? DeliveryInstructions);
public record OrderLineRequest
{
    /// <summary>Menu item identifier; Addis example 11 for Shiro.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Menu item ID must be a positive whole number.")]
    public int MenuItemId { get; init; } = 11;
    /// <summary>Requested number of servings; example 2.</summary>
    [Range(1, 50, ErrorMessage = "Quantity must be between 1 and 50.")]
    public int Quantity { get; init; } = 2;
}
/// <summary>Request body used to place a customer order.</summary>
/// <remarks>The server calculates the order total from current menu prices and the restaurant delivery fee.</remarks>
/// <example>
/// {
///   "customerName": "Example Customer",
///   "customerMobile": "0911000000",
///   "restaurantId": 1,
///   "deliveryArea": "Bole",
///   "items": [ { "menuItemId": 11, "quantity": 2 } ],
///   "deliveryInstructions": "Please leave the order at reception."
/// }
/// </example>
public class CreateOrderRequest : IValidatableObject
{
    /// <summary>Customer display name. Never write this value to application logs.</summary>
    [Required(ErrorMessage = "Customer name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Customer name must contain between 2 and 100 characters.")]
    public string CustomerName { get; set; } = "Example Customer";
    /// <summary>Identifier of the restaurant receiving the order.</summary>
    [Required(ErrorMessage = "Restaurant ID is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Restaurant ID must be a positive whole number.")]
    public int RestaurantId { get; set; } = 1;
    /// <summary>Delivery area for the order.</summary>
    [Required(ErrorMessage = "Delivery area is required.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Delivery area must contain between 2 and 80 characters.")]
    public string DeliveryArea { get; set; } = "Bole";
    /// <summary>Menu item identifiers and requested quantities.</summary>
    [Required(ErrorMessage = "At least one menu item is required.")]
    [MaxLength(50, ErrorMessage = "An order cannot contain more than 50 item lines.")]
    public List<OrderLineRequest> Items { get; set; } = [new OrderLineRequest()];
    /// <summary>Optional delivery instructions; may contain private details and must not be logged.</summary>
    [StringLength(250, ErrorMessage = "Delivery instructions cannot exceed 250 characters.")]
    [MinLength(1, ErrorMessage = "Delivery instructions cannot be an empty string.")]
    public string? DeliveryInstructions { get; set; } = "Please leave the order at reception.";
    /// <summary>Customer mobile number in an accepted Ethiopian format. Treat as personal information.</summary>
    [Required(ErrorMessage = "Customer mobile number is required.")]
    [EthiopianMobile(ErrorMessage = "Enter a valid Ethiopian mobile number using 09, 07, +2519, +2517, 002519 or 002517 format.")]
    public string CustomerMobile { get; set; } = "0911000000";
    /// <summary>Validates delivery-area and delivery-instruction combinations.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.Equals(DeliveryArea, "Other", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(DeliveryInstructions))
            yield return new ValidationResult("Delivery instructions are required when the delivery area is Other.", [nameof(DeliveryInstructions), nameof(DeliveryArea)]);
    }
}
/// <summary>Request to move an order to a supported status.</summary>
public class UpdateOrderStatusRequest
{
    /// <summary>Requested status; example Preparing.</summary>
    [Required(ErrorMessage = "Order status is required.")]
    [EnumDataType(typeof(OrderStatus), ErrorMessage = "Select a supported order status.")]
    public OrderStatus? Status { get; set; } = OrderStatus.Preparing;
}

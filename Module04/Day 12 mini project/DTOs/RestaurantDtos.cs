namespace AddisEats.Api.DTOs;

/// <summary>Public restaurant information returned by the API.</summary>
/// <param name="Id">Restaurant identifier; example 1.</param>
/// <param name="Name">Restaurant display name; example Bole Sunrise Kitchen.</param>
/// <param name="Area">Addis Ababa service area; example Bole.</param>
/// <param name="DeliveryFee">Delivery fee in ETB; example 45.00.</param>
public record RestaurantDto(int Id, string Name, string Area, decimal DeliveryFee);

/// <summary>A menu item offered by a restaurant.</summary>
/// <param name="Id">Menu item identifier; example 11.</param>
/// <param name="Name">Menu item name; example Shiro.</param>
/// <param name="Category">Menu category; example Main.</param>
/// <param name="Price">Menu price in ETB; example 250.00.</param>
public record MenuItemDto(int Id, string Name, string Category, decimal Price);

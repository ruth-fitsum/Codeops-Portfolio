namespace AddisEats.Api.DTOs;
public record RestaurantDto(int Id, string Name, string Area, decimal DeliveryFee);
public record MenuItemDto(int Id, string Name, string Category, decimal Price);

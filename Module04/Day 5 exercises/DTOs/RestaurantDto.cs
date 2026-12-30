namespace AddisEats.Api.DTOs;

// Deliberately excludes OwnerPhone and CommissionRate.
public record RestaurantDto(
    int Id,
    string Name,
    string Area,
    decimal DeliveryFee
);

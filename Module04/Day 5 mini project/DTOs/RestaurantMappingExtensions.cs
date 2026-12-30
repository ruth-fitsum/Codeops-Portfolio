using AddisEats.Api.Models;

namespace AddisEats.Api.DTOs;

public static class RestaurantMappingExtensions
{
    public static RestaurantDto ToDto(this Restaurant restaurant)
    {
        return new RestaurantDto(
            restaurant.Id,
            restaurant.Name,
            restaurant.Area,
            restaurant.DeliveryFee
        );
    }
}

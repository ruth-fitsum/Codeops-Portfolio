using AddisEats.Api.Models;

namespace AddisEats.Api.DTOs;

public static class MappingExtensions
{
    public static RestaurantDto ToDto(this Restaurant restaurant) =>
        new(restaurant.Id, restaurant.Name, restaurant.Area, restaurant.DeliveryFee);

    public static OrderDto ToDto(this Order order) =>
        new(order.Id, order.CustomerName, order.RestaurantId, order.DeliveryArea,
            order.TotalEtb, order.Status, order.DeliveryInstructions);

    public static MenuItemDto ToDto(this MenuItem item) =>
        new(item.Id, item.Name, item.Category, item.Price);
}

using AddisEats.Api.Models;
namespace AddisEats.Api.DTOs;
public static class MappingExtensions {
 public static RestaurantDto ToDto(this Restaurant r) => new(r.Id,r.Name,r.Area,r.DeliveryFee);
 public static MenuItemDto ToDto(this MenuItem m) => new(m.Id,m.Name,m.Category,m.Price);
 public static OrderDto ToDto(this Order o) => new(o.Id,o.CustomerName,o.RestaurantId,o.DeliveryArea,o.TotalEtb,o.Status,o.DeliveryInstructions);
}

namespace AddisEats.Api.Models;

public class Restaurant
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public decimal DeliveryFee { get; set; }

    // Internal business information: these properties must not be exposed by RestaurantDto.
    public string OwnerPhone { get; set; } = string.Empty;
    public decimal CommissionRate { get; set; }

    public List<MenuItem> MenuItems { get; set; } = [];
}

namespace AddisEats.Api.Models;
public class Restaurant {
 public int Id { get; set; }
 public string Name { get; set; } = "";
 public string Area { get; set; } = "";
 public decimal DeliveryFee { get; set; }
 public string OwnerPhone { get; set; } = "";
 public decimal CommissionRate { get; set; }
 public List<MenuItem> MenuItems { get; set; } = [];
}

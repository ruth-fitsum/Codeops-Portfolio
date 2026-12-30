using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public class RestaurantService : IRestaurantService
{
    private readonly List<Restaurant> _restaurants =
    [
        new Restaurant
        {
            Id = 1, Name = "Bole Sunrise Kitchen", Area = "Bole", DeliveryFee = 45m,
            OwnerPhone = "0911000001", CommissionRate = 0.12m,
            MenuItems = [new(1, "Shiro", "Vegan", 250m), new(2, "Injera", "Side", 50m)]
        },
        new Restaurant
        {
            Id = 2, Name = "Habesha Table", Area = "Bole", DeliveryFee = 50m,
            OwnerPhone = "0911000002", CommissionRate = 0.10m,
            MenuItems = [new(3, "Doro Wot", "Main", 700m), new(4, "Tibs", "Main", 700m)]
        },
        new Restaurant
        {
            Id = 3, Name = "Green Fork", Area = "Bole", DeliveryFee = 40m,
            OwnerPhone = "0911000003", CommissionRate = 0.11m,
            MenuItems = [new(5, "Misir Wot", "Vegan", 250m)]
        },
        new Restaurant
        {
            Id = 4, Name = "Bole Garden Café", Area = "Bole", DeliveryFee = 35m,
            OwnerPhone = "0911000004", CommissionRate = 0.09m,
            MenuItems = [new(6, "Breakfast Combo", "Breakfast", 320m)]
        },
        new Restaurant
        {
            Id = 5, Name = "Kazanchis Corner", Area = "Kazanchis", DeliveryFee = 55m,
            OwnerPhone = "0911000005", CommissionRate = 0.13m,
            MenuItems = [new(7, "Beef Tibs", "Main", 760m)]
        },
        new Restaurant
        {
            Id = 6, Name = "Blue Nile Kitchen", Area = "Kazanchis", DeliveryFee = 50m,
            OwnerPhone = "0911000006", CommissionRate = 0.12m,
            MenuItems = [new(8, "Kitfo", "Main", 850m), new(9, "Gomen", "Side", 180m)]
        },
        new Restaurant
        {
            Id = 7, Name = "Mekdes Coffee House", Area = "Kazanchis", DeliveryFee = 30m,
            OwnerPhone = "0911000007", CommissionRate = 0.08m,
            MenuItems = []
        },
        new Restaurant
        {
            Id = 8, Name = "Piassa Heritage Café", Area = "Piassa", DeliveryFee = 40m,
            OwnerPhone = "0911000008", CommissionRate = 0.10m,
            MenuItems = [new(10, "Ful", "Breakfast", 220m)]
        },
        new Restaurant
        {
            Id = 9, Name = "Taitu Street Kitchen", Area = "Piassa", DeliveryFee = 45m,
            OwnerPhone = "0911000009", CommissionRate = 0.11m,
            MenuItems = [new(11, "Special Tibs", "Main", 780m)]
        },
        new Restaurant
        {
            Id = 10, Name = "CMC Family Restaurant", Area = "CMC", DeliveryFee = 65m,
            OwnerPhone = "0911000010", CommissionRate = 0.14m,
            MenuItems = [new(12, "Doro Wot", "Main", 720m)]
        },
        new Restaurant
        {
            Id = 11, Name = "North Star Eatery", Area = "CMC", DeliveryFee = 60m,
            OwnerPhone = "0911000011", CommissionRate = 0.12m,
            MenuItems = [new(13, "Shiro", "Vegan", 260m)]
        },
        new Restaurant
        {
            Id = 12, Name = "Family Oven", Area = "CMC", DeliveryFee = 55m,
            OwnerPhone = "0911000012", CommissionRate = 0.10m,
            MenuItems = []
        }
    ];

    public IReadOnlyList<Restaurant> Search(string? area, int page, int limit)
    {
        IEnumerable<Restaurant> query = _restaurants;

        if (!string.IsNullOrWhiteSpace(area))
        {
            query = query.Where(restaurant =>
                restaurant.Area.Equals(area.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        return query
            .OrderBy(restaurant => restaurant.Id)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToList();
    }

    public Restaurant? GetById(int id)
    {
        return _restaurants.FirstOrDefault(restaurant => restaurant.Id == id);
    }

    public IReadOnlyList<MenuItem>? GetMenuByRestaurantId(int restaurantId)
    {
        var restaurant = GetById(restaurantId);

        return restaurant is null ? null : restaurant.MenuItems;
    }
}

using AddisEats.Api.DTOs;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public class RestaurantService : IRestaurantService
{
    private readonly List<Restaurant> _restaurants =
    [
        CreateRestaurant(1, "Bole Sunrise Kitchen", "Bole", 45m, "0911000001", 0.12m,
            ("Shiro", "Vegan", 250m), ("Misir Wot", "Vegan", 250m), ("Doro Wot", "Main", 700m),
            ("Tibs", "Main", 700m), ("Injera", "Side", 50m), ("Tej", "Drink", 180m)),
        CreateRestaurant(2, "Habesha Table", "Bole", 50m, "0911000002", 0.10m,
            ("Kitfo", "Main", 850m), ("Gomen", "Side", 180m), ("Kik Alicha", "Vegan", 240m),
            ("Firfir", "Breakfast", 280m), ("Injera", "Side", 50m), ("Coffee", "Drink", 60m)),
        CreateRestaurant(3, "Green Fork", "Bole", 40m, "0911000003", 0.11m,
            ("Vegetable Pasta", "Main", 390m), ("Salad", "Side", 220m), ("Falafel", "Main", 360m),
            ("Lentil Soup", "Starter", 190m), ("Fresh Juice", "Drink", 130m), ("Fruit Bowl", "Dessert", 170m)),
        CreateRestaurant(4, "Bole Garden Cafe", "Bole", 35m, "0911000004", 0.09m,
            ("Omelette", "Breakfast", 260m), ("Chechebsa", "Breakfast", 280m), ("Ful", "Breakfast", 220m),
            ("Macchiato", "Drink", 65m), ("Cake", "Dessert", 160m), ("Club Sandwich", "Main", 340m)),
        CreateRestaurant(5, "Kazanchis Corner", "Kazanchis", 55m, "0911000005", 0.13m,
            ("Beef Tibs", "Main", 760m), ("Special Kitfo", "Main", 900m), ("Shiro", "Vegan", 250m),
            ("Gomen", "Side", 180m), ("Rice", "Side", 150m), ("Soft Drink", "Drink", 70m)),
        CreateRestaurant(6, "Blue Nile Kitchen", "Kazanchis", 50m, "0911000006", 0.12m,
            ("Doro Wot", "Main", 720m), ("Siga Tibs", "Main", 780m), ("Misir Wot", "Vegan", 250m),
            ("Azifa", "Starter", 200m), ("Injera", "Side", 50m), ("Buna", "Drink", 60m)),
        CreateRestaurant(7, "Mekdes Coffee House", "Kazanchis", 30m, "0911000007", 0.08m,
            ("Macchiato", "Drink", 65m), ("Espresso", "Drink", 55m), ("Latte", "Drink", 110m),
            ("Sambusa", "Snack", 90m), ("Dabo", "Bakery", 80m), ("Carrot Cake", "Dessert", 170m)),
        CreateRestaurant(8, "Piassa Heritage Cafe", "Piassa", 40m, "0911000008", 0.10m,
            ("Ful", "Breakfast", 220m), ("Fasolia", "Vegan", 240m), ("Pasta", "Main", 350m),
            ("Tuna Sandwich", "Snack", 280m), ("Tea", "Drink", 45m), ("Baklava", "Dessert", 190m)),
        CreateRestaurant(9, "Taitu Street Kitchen", "Piassa", 45m, "0911000009", 0.11m,
            ("Special Tibs", "Main", 780m), ("Kitfo", "Main", 850m), ("Shiro", "Vegan", 250m),
            ("Timatim Fitfit", "Starter", 190m), ("Injera", "Side", 50m), ("Honey Wine", "Drink", 180m)),
        CreateRestaurant(10, "CMC Family Restaurant", "CMC", 65m, "0911000010", 0.14m,
            ("Doro Wot", "Main", 720m), ("Tibs", "Main", 700m), ("Shiro", "Vegan", 250m),
            ("Rice", "Side", 160m), ("Juice", "Drink", 130m), ("Baklava", "Dessert", 190m)),
        CreateRestaurant(11, "North Star Eatery", "CMC", 60m, "0911000011", 0.12m,
            ("Kitfo", "Main", 850m), ("Gomen", "Side", 180m), ("Misir Wot", "Vegan", 250m),
            ("Pasta", "Main", 380m), ("Coffee", "Drink", 60m), ("Fruit Salad", "Dessert", 170m)),
        CreateRestaurant(12, "Family Oven", "CMC", 55m, "0911000012", 0.10m,
            ("Chicken Sandwich", "Snack", 320m), ("Beef Burger", "Main", 480m), ("Cheese Pizza", "Main", 520m),
            ("Garlic Bread", "Side", 150m), ("Lemonade", "Drink", 110m), ("Chocolate Cake", "Dessert", 180m))
    ];

    private static Restaurant CreateRestaurant(
        int id, string name, string area, decimal fee, string phone, decimal commission,
        params (string Name, string Category, decimal Price)[] menu) =>
        new()
        {
            Id = id,
            Name = name,
            Area = area,
            DeliveryFee = fee,
            OwnerPhone = phone,
            CommissionRate = commission,
            MenuItems = menu.Select((item, index) =>
                new MenuItem(id * 10 + index + 1, item.Name, item.Category, item.Price)).ToList()
        };

    public IReadOnlyList<Restaurant> Search(RestaurantQuery query)
    {
        IEnumerable<Restaurant> results = _restaurants;

        var requestedAreas = query.Areas
            .Where(area => !string.IsNullOrWhiteSpace(area))
            .Select(area => area.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (requestedAreas.Count > 0)
        {
            results = results.Where(r => requestedAreas.Contains(r.Area));
        }
        else if (!string.IsNullOrWhiteSpace(query.Area))
        {
            results = results.Where(r =>
                r.Area.Equals(query.Area.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (query.MaxFeeEtb.HasValue)
        {
            results = results.Where(r => r.DeliveryFee <= query.MaxFeeEtb.Value);
        }

        return results.OrderBy(r => r.Id)
            .Skip((query.Page - 1) * query.Limit)
            .Take(query.Limit)
            .ToList();
    }

    public Restaurant? GetById(int id) =>
        _restaurants.FirstOrDefault(r => r.Id == id);

    public IReadOnlyList<MenuItem>? GetMenuByRestaurantId(int restaurantId) =>
        GetById(restaurantId)?.MenuItems;
}

using AddisEats.MenuApi.Models;

namespace AddisEats.MenuApi.Services;

public class MenuService : IMenuService
{
    private readonly List<MenuItem> _items =
    [
        new MenuItem(1, "Shiro", "Vegan", 250m),
        new MenuItem(2, "Misir Wot", "Vegan", 250m),
        new MenuItem(3, "Doro Wot", "Main Dish", 700m),
        new MenuItem(4, "Injera", "Side Dish", 50m),
        new MenuItem(5, "Tibs", "Main Dish", 700m),
        new MenuItem(6, "Kitfo", "Main Dish", 800m)
    ];

    public IReadOnlyList<MenuItem> GetAll(string? category, int pageSize)
    {
        IEnumerable<MenuItem> query = _items;
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(item => item.Category.Equals(category.Trim(), StringComparison.OrdinalIgnoreCase));
        return query.OrderBy(item => item.Id).Take(pageSize).ToList();
    }

    public MenuItem? GetById(int id) => _items.FirstOrDefault(item => item.Id == id);

    public MenuItem Add(string name, string category, decimal price)
    {
        if (price <= 0m)
            throw new ArgumentException("Menu item price must be greater than zero ETB.", nameof(price));
        int nextId = _items.Count == 0 ? 1 : _items.Max(item => item.Id) + 1;
        MenuItem item = new(nextId, name.Trim(), category.Trim(), price);
        _items.Add(item);
        return item;
    }
}

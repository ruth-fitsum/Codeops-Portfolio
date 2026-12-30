namespace AddisEats.OrderBook.Models;

public sealed record MenuItem
{
    public int Id { get; }
    public string Name { get; }
    public string Category { get; }
    public decimal Price { get; }

    public MenuItem(int id, string name, string category, decimal price)
    {
        if (price <= 0m)
            throw new ArgumentException("Menu item price must be greater than zero.", nameof(price));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Menu item name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Menu item category is required.", nameof(category));

        Id = id;
        Name = name.Trim();
        Category = category.Trim();
        Price = price;
    }
}

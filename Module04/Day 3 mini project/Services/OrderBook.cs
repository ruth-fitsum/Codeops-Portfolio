using AddisEats.OrderBook.Models;

namespace AddisEats.OrderBook.Services;

public sealed class OrderBook
{
    private const int PageSize = 5;
    private readonly List<Order> _orders = new();

    public IReadOnlyList<Order> Orders => _orders.AsReadOnly();

    public void AddOrder(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        _orders.Add(order);
    }

    public List<Order> GetOrdersForArea(string area) =>
        _orders
            .Where(order => order.Area.Equals(area, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(order => order.Total)
            .ToList();

    public decimal GetTotalRevenue() =>
        _orders.Sum(order => order.Total);

    // Measures category popularity by total units sold. Returns null when empty.
    // Alphabetical ordering breaks ties deterministically.
    public string? GetBusiestCategory() =>
        _orders
            .SelectMany(order => order.Lines)
            .GroupBy(line => line.Item.Category)
            .Select(group => new
            {
                Category = group.Key,
                UnitsSold = group.Sum(line => line.Quantity)
            })
            .OrderByDescending(result => result.UnitsSold)
            .ThenBy(result => result.Category)
            .Select(result => result.Category)
            .FirstOrDefault();

    // One-based pages preserve insertion order; page 1 and page 2 cannot overlap.
    public List<Order> GetPage(int pageNumber)
    {
        if (pageNumber <= 0)
            throw new ArgumentException("Page number must be greater than zero.", nameof(pageNumber));

        return _orders
            .Skip((pageNumber - 1) * PageSize)
            .Take(PageSize)
            .ToList();
    }
}

namespace AddisEats.OrderBook.Models;

public sealed class Order
{
    private readonly List<OrderLine> _lines;

    public int Id { get; }
    public string Customer { get; }
    public string Area { get; }
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();
    public decimal Total => _lines.Sum(line => line.LineTotal);

    public Order(int id, string customer, string area, IEnumerable<OrderLine> lines)
    {
        if (string.IsNullOrWhiteSpace(customer))
            throw new ArgumentException("Customer name is required.", nameof(customer));
        if (string.IsNullOrWhiteSpace(area))
            throw new ArgumentException("Delivery area is required.", nameof(area));
        ArgumentNullException.ThrowIfNull(lines);

        _lines = lines.ToList();
        if (_lines.Count == 0)
            throw new ArgumentException("An order must contain at least one order line.", nameof(lines));
        if (_lines.Any(line => line is null))
            throw new ArgumentException("Order lines cannot contain null values.", nameof(lines));

        Id = id;
        Customer = customer.Trim();
        Area = area.Trim();
    }
}

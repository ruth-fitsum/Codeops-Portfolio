namespace AddisEats.OrderBook.Models;

public sealed record OrderLine
{
    public MenuItem Item { get; }
    public int Quantity { get; }
    public decimal LineTotal => Item.Price * Quantity;

    public OrderLine(MenuItem item, int quantity)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (quantity <= 0)
            throw new ArgumentException("Order quantity must be greater than zero.", nameof(quantity));

        Item = item;
        Quantity = quantity;
    }
}

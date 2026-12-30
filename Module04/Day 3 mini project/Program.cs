using AddisEats.OrderBook.Models;
using AddisEats.OrderBook.Services;

namespace AddisEats.OrderBook;

internal static class Program
{
    private static void Main()
    {
        List<MenuItem> menu = new()
        {
            new MenuItem(1, "Shiro", "Vegan", 250m),
            new MenuItem(2, "Doro Wot", "Traditional", 700m),
            new MenuItem(3, "Misir", "Vegan", 250m),
            new MenuItem(4, "Tibs", "Meat", 700m),
            new MenuItem(5, "Injera", "Sides", 50m),
            new MenuItem(6, "Kitfo", "Meat", 800m)
        };

        // Worked start: build and print one hard-coded order first.
        Order firstOrder = new(
            1001, "Abebe", "Bole",
            new List<OrderLine>
            {
                new(menu.Single(item => item.Id == 1), 2),
                new(menu.Single(item => item.Id == 2), 1),
                new(menu.Single(item => item.Id == 5), 3)
            });

        PrintOrder(firstOrder);

        OrderBook orderBook = new();
        orderBook.AddOrder(firstOrder);
        orderBook.AddOrder(new Order(1002, "Hana", "Kazanchis",
            new[] { new OrderLine(menu.Single(item => item.Id == 6), 1) }));
        orderBook.AddOrder(new Order(1003, "Dawit", "Bole",
            new[] { new OrderLine(menu.Single(item => item.Id == 4), 2) }));
        orderBook.AddOrder(new Order(1004, "Sara", "Piassa",
            new[] { new OrderLine(menu.Single(item => item.Id == 3), 3) }));
        orderBook.AddOrder(new Order(1005, "Meron", "Bole",
            new[] { new OrderLine(menu.Single(item => item.Id == 5), 4) }));
        orderBook.AddOrder(new Order(1006, "Yonas", "Kazanchis",
            new[]
            {
                new OrderLine(menu.Single(item => item.Id == 1), 1),
                new OrderLine(menu.Single(item => item.Id == 4), 1)
            }));

        Console.WriteLine("\nBOLE ORDERS (TOTAL DESCENDING)");
        orderBook.GetOrdersForArea("Bole").ForEach(order =>
            Console.WriteLine($"#{order.Id} {order.Customer}: {order.Total:N2} ETB"));

        Console.WriteLine($"\nTOTAL REVENUE: {orderBook.GetTotalRevenue():N2} ETB");
        Console.WriteLine($"BUSIEST CATEGORY: {orderBook.GetBusiestCategory() ?? "No orders yet"}");

        Console.WriteLine("\nPAGE 2");
        orderBook.GetPage(2).ForEach(order =>
            Console.WriteLine($"#{order.Id} {order.Customer}: {order.Total:N2} ETB"));

        OrderBook emptyBook = new();
        Console.WriteLine($"\nEMPTY BOOK CATEGORY: {emptyBook.GetBusiestCategory() ?? "None"}");
    }

    private static void PrintOrder(Order order)
    {
        Console.WriteLine("ADDIS EATS - ORDER RECEIPT");
        Console.WriteLine($"Order: #{order.Id}");
        Console.WriteLine($"Customer: {order.Customer}");
        Console.WriteLine($"Area: {order.Area}");
        Console.WriteLine("------------------------------------------");

        order.Lines.ToList().ForEach(line =>
            Console.WriteLine($"{line.Item.Name,-18} x {line.Quantity,2}  {line.LineTotal,10:N2} ETB"));

        Console.WriteLine("------------------------------------------");
        Console.WriteLine($"TOTAL: {order.Total:N2} ETB");
    }
}

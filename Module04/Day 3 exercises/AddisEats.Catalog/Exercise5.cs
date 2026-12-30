namespace AddisEats.Catalog;

public static class Exercise5
{
    public static void Run()
    {
        Console.WriteLine("\n5. LINQ ORDER QUERIES");
        List<Order> orders = CreateSampleOrders();

        List<Order> boleOrders = OrderQueries.GetBoleOrdersOver500(orders);
        List<string> customerNames = OrderQueries.GetCustomerNamesAlphabetically(orders);
        decimal kazanchisRevenue = OrderQueries.GetKazanchisRevenue(orders);
        List<Order> thirdPage = OrderQueries.GetNewestPage(orders);

        Console.WriteLine("Bole orders over 500 ETB:");
        foreach (Order order in boleOrders)
            Console.WriteLine($"  Order {order.Id}: {order.CustomerName}, {order.Amount:N2} ETB");

        Console.WriteLine($"Customer names alphabetically: {string.Join(", ", customerNames)}");
        Console.WriteLine($"Kazanchis revenue: {kazanchisRevenue:N2} ETB");
        Console.WriteLine($"Page 3 contains {thirdPage.Count} order(s) from the sample list (10 per page).");
    }

    private static List<Order> CreateSampleOrders()
    {
        string[] names = { "Sara", "Abebe", "Meron", "Dawit", "Hana", "Kebede", "Liya", "Miki", "Rahel", "Yonas", "Sami", "Tigist", "Biniam", "Martha", "Robel", "Selam", "Nahom", "Eden", "Daniel", "Almaz", "Betty", "Bereket", "Helen", "Kaleb", "Mulu" };
        string[] areas = { "Bole", "Kazanchis", "Piassa" };
        DateTime firstDate = new(2026, 1, 1);

        return Enumerable.Range(1, 25)
            .Select(index => new Order
            {
                Id = index,
                CustomerName = names[index - 1],
                Area = areas[(index - 1) % areas.Length],
                Amount = 250m + (index * 40m),
                OrderDate = firstDate.AddDays(index)
            })
            .ToList();
    }
}

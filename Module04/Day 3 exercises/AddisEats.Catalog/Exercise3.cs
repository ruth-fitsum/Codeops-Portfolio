namespace AddisEats.Catalog;

public static class Exercise3
{
    public static void Run()
    {
        Console.WriteLine("\n3. RESTAURANT CLASS");
        Restaurant restaurant = new Restaurant
        {
            Id = 14,
            Name = "Habesha Eatery",
            Area = "Bole"
        };

        Console.WriteLine($"Id set during initialization: {restaurant.Id}");
        restaurant.Name = "Habesha Kitchen";
        Console.WriteLine($"Name changed through set: {restaurant.Name}");
        Console.WriteLine($"Computed DisplayName: {restaurant.DisplayName}");
        Console.WriteLine("Id is init-only: assigning it after the object initializer would cause a compiler error.");
    }
}

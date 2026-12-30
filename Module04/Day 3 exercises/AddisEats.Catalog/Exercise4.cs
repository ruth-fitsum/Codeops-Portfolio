namespace AddisEats.Catalog;

public static class Exercise4
{
    public static void Run()
    {
        Console.WriteLine("\n4. RECORD VS CLASS EQUALITY");
        Customer recordOne = new("Abebe", "+251911111111");
        Customer recordTwo = new("Abebe", "+251911111111");
        Console.WriteLine($"Two identical record values are equal: {recordOne == recordTwo}");

        CustomerClass classOne = new("Abebe", "+251911111111");
        CustomerClass classTwo = new("Abebe", "+251911111111");
        Console.WriteLine($"Two separate class instances are equal: {classOne == classTwo}");
        Console.WriteLine("One-line difference: records compare their stored values by default, while classes compare object references by default.");
    }
}

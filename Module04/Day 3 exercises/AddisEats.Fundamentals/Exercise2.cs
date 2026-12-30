namespace AddisEats.Fundamentals;

public static class Exercise2
{
    public static void Describe(int value)
    {
        Console.WriteLine($"Describe(int) selected: {value}");
    }

    public static void Describe(string value)
    {
        Console.WriteLine($"Describe(string) selected: {value}");
    }

    public static void Describe(decimal value)
    {
        Console.WriteLine($"Describe(decimal) selected: {value:N2}");
    }

    public static void Run()
    {
        Console.WriteLine("\n2. METHOD OVERLOADING");
        Describe(7);
        Describe("Injera");
        Describe(125.50m);
        Console.WriteLine("A fourth Describe(int) that differs only by return type is illegal; see Exercise2_ReturnTypeOnly_Error.txt.");
    }
}

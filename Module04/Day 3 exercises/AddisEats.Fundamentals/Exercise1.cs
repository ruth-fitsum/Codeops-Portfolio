namespace AddisEats.Fundamentals;

public static class Exercise1
{
    public static decimal DeliveryFee(string area, bool isVip = false)
    {
        if (isVip)
        {
            return 0m;
        }

        return area.Trim().ToLowerInvariant() switch
        {
            "bole" => 50m,
            "kazanchis" => 40m,
            "piassa" => 60m,
            _ => 75m
        };
    }

    public static void Run()
    {
        Console.WriteLine("\n1. DELIVERY FEE");
        decimal positionalCall = DeliveryFee("Bole", true);
        decimal namedCall = DeliveryFee(area: "Kazanchis", isVip: false);
        decimal defaultCall = DeliveryFee("Piassa");

        Console.WriteLine($"Positional arguments (Bole, VIP): {positionalCall:N2} ETB");
        Console.WriteLine($"Named arguments (Kazanchis):       {namedCall:N2} ETB");
        Console.WriteLine($"Default argument (Piassa):         {defaultCall:N2} ETB");
    }
}

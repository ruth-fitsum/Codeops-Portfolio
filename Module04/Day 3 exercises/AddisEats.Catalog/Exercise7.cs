namespace AddisEats.Catalog;

public static class Exercise7
{
    public static void Run()
    {
        Console.WriteLine("\n7. TRY / CATCH / FINALLY");
        DemonstrateValidation(250m);
        DemonstrateValidation(0m);
    }

    private static void DemonstrateValidation(decimal amount)
    {
        Console.WriteLine($"Checking {amount:N2} ETB...");

        try
        {
            AmountValidator.EnsurePositiveAmount(amount);
            Console.WriteLine("Amount accepted.");
        }
        catch (ArgumentException exception)
        {
            Console.WriteLine($"Caught exception: {exception.Message}");
        }
        finally
        {
            Console.WriteLine("Finally block executed.");
        }
    }
}

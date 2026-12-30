namespace AddisEats.Catalog;

public static class Exercise6
{
    public static void Run()
    {
        Console.WriteLine("\n6. INTERFACE-BASED DISCOUNT POLICIES");
        const decimal originalAmount = 500m;

        IDiscountPolicy tenPercent = new TenPercentDiscountPolicy();
        IDiscountPolicy fiftyBirr = new FiftyBirrDiscountPolicy();
        IDiscountPolicy loyalty = new LoyaltyDiscountPolicy();

        PrintDiscount("10% off", originalAmount, tenPercent);
        PrintDiscount("50 ETB off", originalAmount, fiftyBirr);
        PrintDiscount("Loyalty 15% off", originalAmount, loyalty);
    }

    private static void PrintDiscount(string policyName, decimal amount, IDiscountPolicy policy)
    {
        decimal finalAmount = DiscountCalculator.ApplyPolicy(amount, policy);
        Console.WriteLine($"{policyName,-20}: {amount:N2} ETB -> {finalAmount:N2} ETB");
    }
}

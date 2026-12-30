namespace AddisEats.Catalog;

public static class DiscountCalculator
{
    public static decimal ApplyPolicy(decimal amount, IDiscountPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        return policy.Apply(amount);
    }
}

namespace AddisEats.Catalog;

public class FiftyBirrDiscountPolicy : IDiscountPolicy
{
    public decimal Apply(decimal amount) => Math.Max(0m, amount - 50m);
}

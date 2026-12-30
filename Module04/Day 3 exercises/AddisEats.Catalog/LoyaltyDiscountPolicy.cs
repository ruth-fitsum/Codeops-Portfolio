namespace AddisEats.Catalog;

public class LoyaltyDiscountPolicy : IDiscountPolicy
{
    public decimal Apply(decimal amount) => amount * 0.85m;
}

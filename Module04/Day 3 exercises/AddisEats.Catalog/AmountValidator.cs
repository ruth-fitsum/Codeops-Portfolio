namespace AddisEats.Catalog;

public static class AmountValidator
{
    public static void EnsurePositiveAmount(decimal amount)
    {
        if (amount <= 0m)
        {
            throw new ArgumentException("The ETB amount must be greater than zero.", nameof(amount));
        }
    }
}

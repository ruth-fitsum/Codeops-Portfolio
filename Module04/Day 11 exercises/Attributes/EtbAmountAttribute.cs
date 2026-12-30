using System.ComponentModel.DataAnnotations;
namespace AddisEats.Api.Attributes;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class EtbAmountAttribute : ValidationAttribute
{
    public EtbAmountAttribute() => ErrorMessage = "Enter an ETB amount greater than zero with no more than two decimal places.";
    public override bool IsValid(object? value)
    {
        if (value is null) return true; // [Required] handles missing values separately.
        if (value is not decimal amount || amount <= 0) return false;
        return decimal.Round(amount, 2) == amount;
    }
}

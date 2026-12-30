using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
namespace AddisEats.Api.Attributes;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class EthiopianMobileAttribute : ValidationAttribute
{
    private static readonly Regex Pattern = new(@"^(?:(?:09|07)\d{8}|\+251(?:9|7)\d{8}|00251(?:9|7)\d{8})$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    public EthiopianMobileAttribute() => ErrorMessage = "Enter a valid Ethiopian mobile number: 09…, 07…, +2519…, +2517…, 002519… or 002517….";
    public override bool IsValid(object? value) => value is string phone && Pattern.IsMatch(phone);
}

namespace AddisEats.Api.Services;

public sealed class TeleBirrProvider : IPaymentProvider
{
    public string Name => "TeleBirr";
    public string CreatePaymentReference(decimal amountEtb) => $"TB-{Guid.NewGuid():N}";
}

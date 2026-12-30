namespace AddisEats.Api.Services;

public sealed class CbeBirrProvider : IPaymentProvider
{
    public string Name => "CBE Birr";
    public string CreatePaymentReference(decimal amountEtb) => $"CBE-{Guid.NewGuid():N}";
}

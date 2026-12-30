namespace AddisEats.Api.Services;

public interface IPaymentProvider
{
    string Name { get; }
    string CreatePaymentReference(decimal amountEtb);
}

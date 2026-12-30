using AddisEats.Api.Attributes;

namespace AddisEats.Api.Models;

public enum UserRole
{
    Customer,
    Restaurant,
    Courier
}

public sealed class User
{
    public int Id { get; set; }

    [EthiopianMobile]
    public string MobileNumber { get; set; } = "";

    public string DisplayName { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    public UserRole Role { get; set; } = UserRole.Customer;
}

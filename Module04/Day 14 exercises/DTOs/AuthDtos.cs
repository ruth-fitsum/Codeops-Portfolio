using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Attributes;
using AddisEats.Api.Models;

namespace AddisEats.Api.DTOs;

public sealed class PublicRegisterRequest
{
    [Required(ErrorMessage = "Mobile number is required.")]
    [EthiopianMobile]
    public string MobileNumber { get; set; } = "";

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    public string Password { get; set; } = "";
}

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Mobile number is required.")]
    [EthiopianMobile]
    public string MobileNumber { get; set; } = "";

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Role is required.")]
    [EnumDataType(typeof(UserRole), ErrorMessage = "Role must be Customer, Restaurant, or Courier.")]
    public UserRole? Role { get; set; } = UserRole.Customer;
}

public sealed record UserResponseDto(int Id, string MobileNumber, string Name, UserRole Role);

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Mobile number is required.")]
    [EthiopianMobile]
    public string MobileNumber { get; set; } = "";

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = "";
}

public sealed record TokenPairResponse(
    string AccessToken,
    int ExpiresInSeconds,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc);

public sealed class RefreshTokenRequest
{
    [Required(ErrorMessage = "Refresh token is required.")]
    public string RefreshToken { get; set; } = "";
}

public sealed class LogoutRequest
{
    [Required(ErrorMessage = "Refresh token is required.")]
    public string RefreshToken { get; set; } = "";
}

public sealed class ChangePasswordRequest
{
    [Required(ErrorMessage = "Current password is required.")]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "New password is required.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "New password must be at least 8 characters.")]
    public string NewPassword { get; set; } = "";
}

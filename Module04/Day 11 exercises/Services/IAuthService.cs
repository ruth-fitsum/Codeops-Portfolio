using AddisEats.Api.DTOs;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public interface IAuthService
{
    Result<UserResponseDto> Register(RegisterRequest request);
    Result<TokenPairResponse> Login(LoginRequest request);
    Result<TokenPairResponse> Refresh(string refreshToken);
    Result<bool> Logout(string refreshToken);
}

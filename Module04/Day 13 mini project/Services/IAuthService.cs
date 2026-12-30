using AddisEats.Api.DTOs;

namespace AddisEats.Api.Services;

public interface IAuthService
{
    Result<UserResponseDto> RegisterPublic(PublicRegisterRequest request);
    Result<UserResponseDto> Register(RegisterRequest request);
    Result<TokenPairResponse> Login(LoginRequest request);
    Result<TokenPairResponse> Refresh(string refreshToken);
    Result<bool> Logout(string refreshToken);
    Result<bool> ChangePassword(int userId, ChangePasswordRequest request);
}

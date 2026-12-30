using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace AddisEats.Api.Services;

public sealed class AuthService : IAuthService
{
    private const int AccessTokenMinutes = 15;
    private const int RefreshTokenDays = 14;

    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;
    private readonly PasswordHasher<User> _passwordHasher = new();
    private readonly List<User> _users = [];
    private readonly List<RefreshToken> _refreshTokens = [];
    private readonly object _lock = new();
    private int _nextUserId = 1;

    public AuthService(IConfiguration configuration, ILogger<AuthService> logger)
    {
        _configuration = configuration;
        _logger = logger;
        SeedUsers();
    }

    private void SeedUsers()
    {
        CreateUserInternal("0911000001", "Selamawit Kebede", "CustomerPass123!", UserRole.Customer);
        CreateUserInternal("0911000002", "Bole Sunrise Kitchen", "RestaurantPass123!", UserRole.Restaurant);
        CreateUserInternal("0911000003", "Dawit Tadesse", "CourierPass123!", UserRole.Courier);
    }

    private User CreateUserInternal(string mobile, string displayName, string plainPassword, UserRole role)
    {
        var user = new User
        {
            Id = _nextUserId++,
            MobileNumber = mobile.Trim(),
            DisplayName = displayName.Trim(),
            Role = role
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, plainPassword);
        _users.Add(user);
        return user;
    }

    public Result<UserResponseDto> Register(RegisterRequest request)
    {
        lock (_lock)
        {
            var normalizedMobile = request.MobileNumber.Trim();
            if (_users.Any(u => string.Equals(u.MobileNumber, normalizedMobile, StringComparison.Ordinal)))
            {
                _logger.LogWarning("Registration rejected: duplicate mobile account attempted.");
                return Result<UserResponseDto>.Failure("MOBILE_ALREADY_REGISTERED", "An account with this mobile number already exists.");
            }

            var role = request.Role ?? UserRole.Customer;
            var user = CreateUserInternal(normalizedMobile, request.DisplayName, request.Password, role);
            _logger.LogInformation("Registered new user {UserId} with role {Role}.", user.Id, user.Role);

            // Never include Password or PasswordHash in the response DTO.
            return Result<UserResponseDto>.Success(new UserResponseDto(user.Id, user.MobileNumber, user.DisplayName, user.Role));
        }
    }

    public Result<TokenPairResponse> Login(LoginRequest request)
    {
        lock (_lock)
        {
            var normalizedMobile = request.MobileNumber.Trim();
            var user = _users.FirstOrDefault(u => string.Equals(u.MobileNumber, normalizedMobile, StringComparison.Ordinal));
            if (user is null)
            {
                _logger.LogWarning("Login failed: unknown mobile account.");
                return Result<TokenPairResponse>.Failure("INVALID_CREDENTIALS", "Invalid mobile number or password.");
            }

            var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
            if (verification == PasswordVerificationResult.Failed)
            {
                _logger.LogWarning("Login failed for user {UserId}: invalid password.", user.Id);
                return Result<TokenPairResponse>.Failure("INVALID_CREDENTIALS", "Invalid mobile number or password.");
            }

            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            }

            var pair = IssueTokenPairLocked(user, replacedToken: null);
            _logger.LogInformation("User {UserId} logged in; issued 15m access token and 14d refresh token.", user.Id);
            return Result<TokenPairResponse>.Success(pair);
        }
    }

    public Result<TokenPairResponse> Refresh(string refreshToken)
    {
        lock (_lock)
        {
            var stored = _refreshTokens.FirstOrDefault(rt => string.Equals(rt.Token, refreshToken, StringComparison.Ordinal));
            if (stored is null)
            {
                _logger.LogWarning("Refresh rejected: token not found.");
                return Result<TokenPairResponse>.Failure("INVALID_REFRESH_TOKEN", "Refresh token is invalid.");
            }

            var now = DateTimeOffset.UtcNow;
            if (stored.IsRevoked)
            {
                _logger.LogWarning("Refresh rejected: attempt to reuse revoked refresh token for user {UserId}.", stored.UserId);
                return Result<TokenPairResponse>.Failure("REFRESH_TOKEN_REVOKED", "Refresh token has already been revoked.");
            }

            if (stored.ExpiresAtUtc <= now)
            {
                _logger.LogWarning("Refresh rejected: expired refresh token for user {UserId}.", stored.UserId);
                return Result<TokenPairResponse>.Failure("REFRESH_TOKEN_EXPIRED", "Refresh token has expired.");
            }

            var user = _users.FirstOrDefault(u => u.Id == stored.UserId);
            if (user is null)
            {
                return Result<TokenPairResponse>.Failure("USER_NOT_FOUND", "Associated user was not found.");
            }

            var newRefreshString = GenerateOpaqueToken();
            stored.IsRevoked = true;
            stored.RevokedAtUtc = now;
            stored.ReplacedBy = newRefreshString;

            var newRefreshRecord = new RefreshToken
            {
                Token = newRefreshString,
                UserId = user.Id,
                CreatedAtUtc = now,
                ExpiresAtUtc = now.AddDays(RefreshTokenDays),
                IsRevoked = false
            };
            _refreshTokens.Add(newRefreshRecord);

            var accessToken = CreateAccessToken(user, now);
            _logger.LogInformation("Rotated refresh token for user {UserId}.", user.Id);

            return Result<TokenPairResponse>.Success(new TokenPairResponse(
                AccessToken: accessToken,
                ExpiresInSeconds: AccessTokenMinutes * 60,
                RefreshToken: newRefreshRecord.Token,
                RefreshTokenExpiresAtUtc: newRefreshRecord.ExpiresAtUtc));
        }
    }

    public Result<bool> Logout(string refreshToken)
    {
        lock (_lock)
        {
            var stored = _refreshTokens.FirstOrDefault(rt => string.Equals(rt.Token, refreshToken, StringComparison.Ordinal));
            if (stored is null)
            {
                _logger.LogWarning("Logout rejected: refresh token not found.");
                return Result<bool>.Failure("INVALID_REFRESH_TOKEN", "Refresh token is invalid.");
            }

            if (!stored.IsRevoked)
            {
                stored.IsRevoked = true;
                stored.RevokedAtUtc = DateTimeOffset.UtcNow;
                _logger.LogInformation("Revoked refresh token for user {UserId} on logout.", stored.UserId);
            }

            return Result<bool>.Success(true);
        }
    }

    private TokenPairResponse IssueTokenPairLocked(User user, string? replacedToken)
    {
        var now = DateTimeOffset.UtcNow;
        var refreshString = GenerateOpaqueToken();

        if (replacedToken is not null)
        {
            var old = _refreshTokens.FirstOrDefault(r => string.Equals(r.Token, replacedToken, StringComparison.Ordinal));
            if (old is not null)
            {
                old.IsRevoked = true;
                old.RevokedAtUtc = now;
                old.ReplacedBy = refreshString;
            }
        }

        var refreshRecord = new RefreshToken
        {
            Token = refreshString,
            UserId = user.Id,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(RefreshTokenDays),
            IsRevoked = false
        };
        _refreshTokens.Add(refreshRecord);

        var accessToken = CreateAccessToken(user, now);
        return new TokenPairResponse(
            AccessToken: accessToken,
            ExpiresInSeconds: AccessTokenMinutes * 60,
            RefreshToken: refreshRecord.Token,
            RefreshTokenExpiresAtUtc: refreshRecord.ExpiresAtUtc);
    }

    private string CreateAccessToken(User user, DateTimeOffset now)
    {
        var issuer = _configuration["Jwt:Issuer"] ?? "AddisEats.Api";
        var audience = _configuration["Jwt:Audience"] ?? "AddisEats.Clients";
        var signingKey = _configuration["Jwt:SigningKey"] ?? "DevOnlySuperSecretKeyForAddisEatsDay11AtLeast32Chars!";

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("role", user.Role.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var tokenDescriptor = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: now.AddMinutes(AccessTokenMinutes).UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
    }

    private static string GenerateOpaqueToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}

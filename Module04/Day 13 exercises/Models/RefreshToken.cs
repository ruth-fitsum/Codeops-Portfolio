namespace AddisEats.Api.Models;

public sealed class RefreshToken
{
    public string Token { get; set; } = "";
    public int UserId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public bool IsRevoked { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
    public string? ReplacedBy { get; set; }
}

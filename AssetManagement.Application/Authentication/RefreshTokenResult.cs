namespace AssetManagement.Application.Authentication;

public sealed class RefreshTokenResult
{
    public string Token { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }
}
namespace AssetManagement.Application.Authentication;

public sealed class RefreshTokenGenerationResult
{
    public string Token { get; set; } = string.Empty;

    public string TokenHash { get; set; } = string.Empty;
}
using AssetManagement.Contracts.Authentication;

namespace AssetManagement.Application.Authentication;

public sealed class LoginResult
{
    public LoginResponse User { get; set; } = new();

    public AccessTokenResult AccessToken { get; set; } = new();

    public RefreshTokenResult RefreshToken { get; set; } = new();
}
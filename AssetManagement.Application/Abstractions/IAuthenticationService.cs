using AssetManagement.Contracts.Authentication;
using AssetManagement.Application.Authentication;

namespace AssetManagement.Application.Abstractions;

public interface IAuthenticationService
{
    Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);


    Task<LoginResult> LoginAsync(
    LoginRequest request,
    CancellationToken cancellationToken = default);
    Task<LoginResult> RefreshAsync(
    string refreshToken,
    CancellationToken cancellationToken = default);
    Task LogoutAsync(
    string? refreshToken,
    CancellationToken cancellationToken = default);

    Task<LoginResponse> GetCurrentUserAsync(
    string userId,
    CancellationToken cancellationToken = default);
}
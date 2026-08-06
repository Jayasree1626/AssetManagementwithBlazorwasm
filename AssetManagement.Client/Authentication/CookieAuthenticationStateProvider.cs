using System.Net.Http.Json;
using System.Security.Claims;
using AssetManagement.Contracts.Authentication;
using Microsoft.AspNetCore.Components.Authorization;

namespace AssetManagement.Client.Authentication;

public sealed class CookieAuthenticationStateProvider
    : AuthenticationStateProvider
{
    private readonly HttpClient _httpClient;

    private LoginResponse? _currentUser;
    private bool _authenticationChecked;

    public CookieAuthenticationStateProvider(
        HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public override async Task<AuthenticationState>
        GetAuthenticationStateAsync()
    {
        if (_authenticationChecked)
        {
            return CreateAuthenticationState(
                _currentUser);
        }

        try
        {
            using HttpResponseMessage response =
                await _httpClient.GetAsync(
                    "api/auth/me");

            if (!response.IsSuccessStatusCode)
            {
                _currentUser = null;
                _authenticationChecked = true;

                return CreateAuthenticationState(null);
            }

            _currentUser =
                await response.Content
                    .ReadFromJsonAsync<LoginResponse>();

            _authenticationChecked = true;

            return CreateAuthenticationState(
                _currentUser);
        }
        catch
        {
            _currentUser = null;
            _authenticationChecked = true;

            return CreateAuthenticationState(null);
        }
    }

    public async Task RefreshAuthenticationStateAsync()
    {
        _authenticationChecked = false;
        _currentUser = null;

        AuthenticationState newState =
            await GetAuthenticationStateAsync();

        NotifyAuthenticationStateChanged(
            Task.FromResult(newState));
    }

    public void MarkUserAsLoggedOut()
    {
        _currentUser = null;
        _authenticationChecked = true;

        AuthenticationState anonymousState =
            CreateAuthenticationState(null);

        NotifyAuthenticationStateChanged(
            Task.FromResult(anonymousState));
    }

    private static AuthenticationState
        CreateAuthenticationState(
            LoginResponse? user)
    {
        if (user is null)
        {
            var anonymousPrincipal =
                new ClaimsPrincipal(
                    new ClaimsIdentity());

            return new AuthenticationState(
                anonymousPrincipal);
        }

        var claims = new List<Claim>
        {
            new(
                ClaimTypes.NameIdentifier,
                user.UserId),

            new(
                ClaimTypes.Name,
                $"{user.FirstName} {user.LastName}"),

            new(
                ClaimTypes.Email,
                user.Email)
        };

        foreach (string role in user.Roles)
        {
            claims.Add(
                new Claim(
                    ClaimTypes.Role,
                    role));
        }

        var identity = new ClaimsIdentity(
            claims,
            authenticationType: "CookieJwt");

        var authenticatedPrincipal =
            new ClaimsPrincipal(identity);

        return new AuthenticationState(
            authenticatedPrincipal);
    }
}
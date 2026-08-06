using AssetManagement.Application.Abstractions;
using AssetManagement.Contracts.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AssetManagement.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthenticationController
    : ControllerBase
{
    private readonly IAuthenticationService
        _authenticationService;

    public AuthenticationController(
        IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    [HttpPost("register")]
    [ProducesResponseType(
        typeof(RegisterResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisterResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var registeredUser =
            await _authenticationService.RegisterAsync(
                request,
                cancellationToken);

        return Created(
            $"/api/users/{registeredUser.UserId}",
            registeredUser);
    }

    [HttpPost("login")]
    [ProducesResponseType(
    typeof(LoginResponse),
    StatusCodes.Status200OK)]
    [ProducesResponseType(
    StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
    StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(
    [FromBody] LoginRequest request,
    CancellationToken cancellationToken)
    {
        var loginResult =
            await _authenticationService.LoginAsync(
                request,
                cancellationToken);

        Response.Cookies.Append(
            "access_token",
            loginResult.AccessToken.Token,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = new DateTimeOffset(
                    loginResult.AccessToken.ExpiresAtUtc),
                Path = "/",
                IsEssential = true
            });
        Response.Cookies.Append(
    "refresh_token",
    loginResult.RefreshToken.Token,
    new CookieOptions
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Expires = new DateTimeOffset(
            loginResult.RefreshToken.ExpiresAtUtc),
        Path = "/api/auth",
        IsEssential = true
    });

        return Ok(loginResult.User);
    }




    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType(
    typeof(LoginResponse),
    StatusCodes.Status200OK)]
    [ProducesResponseType(
    StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Refresh(
    CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(
                "refresh_token",
                out string? refreshToken) ||
            string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized(new
            {
                message = "Refresh token cookie is missing."
            });
        }

        var refreshResult =
            await _authenticationService.RefreshAsync(
                refreshToken,
                cancellationToken);

        Response.Cookies.Append(
            "access_token",
            refreshResult.AccessToken.Token,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = new DateTimeOffset(
                    refreshResult.AccessToken.ExpiresAtUtc),
                Path = "/",
                IsEssential = true
            });

        Response.Cookies.Append(
            "refresh_token",
            refreshResult.RefreshToken.Token,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = new DateTimeOffset(
                    refreshResult.RefreshToken.ExpiresAtUtc),
                Path = "/api/auth",
                IsEssential = true
            });

        return Ok(refreshResult.User);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
     CancellationToken cancellationToken)
    {
        Request.Cookies.TryGetValue(
            "refresh_token",
            out string? refreshToken);

        await _authenticationService.LogoutAsync(
            refreshToken,
            cancellationToken);

        Response.Cookies.Delete(
            "access_token",
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = "/"
            });

        Response.Cookies.Delete(
            "refresh_token",
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = "/api/auth"
            });

        return Ok(new
        {
            message = "Logout successful."
        });

    }

        [Authorize]
        [HttpGet("me")]
        [ProducesResponseType(
    typeof(LoginResponse),
    StatusCodes.Status200OK)]
        [ProducesResponseType(
    StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<LoginResponse>> Me(
    CancellationToken cancellationToken)
        {
            string? userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier)
                ??
                User.FindFirstValue("sub");

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            var currentUser =
                await _authenticationService
                    .GetCurrentUserAsync(
                        userId,
                        cancellationToken);

            return Ok(currentUser);
        }
}
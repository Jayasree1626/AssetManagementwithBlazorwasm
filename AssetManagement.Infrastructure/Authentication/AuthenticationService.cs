using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authentication;
using AssetManagement.Application.Authorization;
using AssetManagement.Application.Exceptions;
using AssetManagement.Contracts.Authentication;
using AssetManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using AssetManagement.Infrastructure.Data;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;


namespace AssetManagement.Infrastructure.Authentication;

public sealed class AuthenticationService
    : IAuthenticationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IRefreshTokenGenerator
    _refreshTokenGenerator;

    private readonly AssetManagementDbContext
        _dbContext;

    private readonly JwtOptions _jwtOptions;

    public AuthenticationService(
     UserManager<ApplicationUser> userManager,
     SignInManager<ApplicationUser> signInManager,
     IJwtTokenGenerator jwtTokenGenerator,
     IRefreshTokenGenerator refreshTokenGenerator,
     AssetManagementDbContext dbContext,
     IOptions<JwtOptions> jwtOptions)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwtTokenGenerator = jwtTokenGenerator;
        _refreshTokenGenerator = refreshTokenGenerator;
        _dbContext = dbContext;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail =
            request.Email.Trim().ToLowerInvariant();

        var existingUser =
            await _userManager.FindByEmailAsync(
                normalizedEmail);

        if (existingUser is not null)
        {
            throw new ConflictException(
                $"A user with email '{normalizedEmail}' already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(
            user,
            request.Password);

        if (!result.Succeeded)
        {
            var errors = result.Errors
                .Select(error => error.Description)
                .ToList();

            throw new IdentityValidationException(errors);
        }
        var roleResult =
    await _userManager.AddToRoleAsync(
        user,
        AppRoles.Employee);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            var errors = roleResult.Errors
                .Select(error => error.Description)
                .ToList();

            throw new IdentityValidationException(errors);
        }

        return new RegisterResponse
        {
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email!
        };
    }

    public async Task<LoginResult> LoginAsync(
    LoginRequest request,
    CancellationToken cancellationToken = default)
    {
        var normalizedEmail =
            request.Email.Trim().ToLowerInvariant();

        var user = await _userManager.FindByEmailAsync(
            normalizedEmail);

        if (user is null || !user.IsActive)
        {
            throw new AuthenticationFailedException(
                "Invalid email or password.");
        }

        var signInResult =
            await _signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            throw new AuthenticationFailedException(
                "The account is temporarily locked. Try again later.");
        }

        if (!signInResult.Succeeded)
        {
            throw new AuthenticationFailedException(
                "Invalid email or password.");
        }

        var roles =
            await _userManager.GetRolesAsync(user);

        var loginResponse = new LoginResponse
        {
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email!,
            Roles = roles.ToList()
        };

        var tokenRequest =
            new TokenGenerationRequest
            {
                UserId = user.Id,
                Email = user.Email!,
                FullName =
                    $"{user.FirstName} {user.LastName}",
                Roles = roles.ToList()
            };

        var accessToken =
    _jwtTokenGenerator.GenerateAccessToken(
        tokenRequest);

        var generatedRefreshToken =
            _refreshTokenGenerator.Generate();

        var refreshTokenExpiresAtUtc =
            DateTime.UtcNow.AddDays(
                _jwtOptions.RefreshTokenExpirationDays);

        var storedRefreshToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = generatedRefreshToken.TokenHash,
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = refreshTokenExpiresAtUtc
        };

        _dbContext.RefreshTokens.Add(storedRefreshToken);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return new LoginResult
        {
            User = loginResponse,

            AccessToken = accessToken,

            RefreshToken = new RefreshTokenResult
            {
                Token = generatedRefreshToken.Token,
                ExpiresAtUtc = refreshTokenExpiresAtUtc
            }
        };

    }

        public async Task<LoginResult> RefreshAsync(
    string refreshToken,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new AuthenticationFailedException(
                "Refresh token is missing.");
        }

        // The browser supplied the actual token.
        // Compute its hash so it can be compared with SQL Server.
        string tokenHash =
            _refreshTokenGenerator.ComputeHash(
                refreshToken);

        var storedToken =
            await _dbContext.RefreshTokens
                .Include(token => token.User)
                .SingleOrDefaultAsync(
                    token => token.TokenHash == tokenHash,
                    cancellationToken);

        if (storedToken is null)
        {
            throw new AuthenticationFailedException(
                "Refresh token is invalid.");
        }

        if (storedToken.IsRevoked)
        {
            await RevokeDescendantTokensAsync(
                storedToken,
                cancellationToken);

            await _dbContext.SaveChangesAsync(
                cancellationToken);

            throw new AuthenticationFailedException(
                "Refresh-token reuse was detected. Please log in again.");
        }

        if (storedToken.IsExpired)
        {
            throw new AuthenticationFailedException(
                "Refresh token has expired.");
        }

        var user = storedToken.User;

        if (!user.IsActive)
        {
            throw new AuthenticationFailedException(
                "The user account is inactive.");
        }

        var roles =
            await _userManager.GetRolesAsync(user);

        var tokenRequest =
            new TokenGenerationRequest
            {
                UserId = user.Id,
                Email = user.Email!,
                FullName =
                    $"{user.FirstName} {user.LastName}",
                Roles = roles.ToList()
            };

        // Generate a new short-lived access JWT.
        var newAccessToken =
            _jwtTokenGenerator.GenerateAccessToken(
                tokenRequest);

        // Generate a completely new refresh token.
        var generatedRefreshToken =
            _refreshTokenGenerator.Generate();

        DateTime nowUtc = DateTime.UtcNow;

        DateTime newRefreshTokenExpiresAtUtc =
            nowUtc.AddDays(
                _jwtOptions.RefreshTokenExpirationDays);

        // Revoke the refresh token that was just used.
        storedToken.RevokedAtUtc = nowUtc;
        storedToken.ReplacedByTokenHash =
            generatedRefreshToken.TokenHash;
        storedToken.RevocationReason =
            "Replaced during refresh-token rotation.";

        // Save the replacement token's hash.
        var newStoredToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash =
                generatedRefreshToken.TokenHash,
            CreatedAtUtc = nowUtc,
            ExpiresAtUtc =
                newRefreshTokenExpiresAtUtc
        };

        _dbContext.RefreshTokens.Add(
            newStoredToken);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        var loginResponse = new LoginResponse
        {
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email!,
            Roles = roles.ToList()
        };

        return new LoginResult
        {
            User = loginResponse,

            AccessToken = newAccessToken,

            RefreshToken = new RefreshTokenResult
            {
                Token =
                    generatedRefreshToken.Token,

                ExpiresAtUtc =
                    newRefreshTokenExpiresAtUtc
            }
        };

    }

public async Task LogoutAsync(
    string? refreshToken,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        string tokenHash =
            _refreshTokenGenerator.ComputeHash(
                refreshToken);

        var storedToken =
            await _dbContext.RefreshTokens
                .SingleOrDefaultAsync(
                    token => token.TokenHash == tokenHash,
                    cancellationToken);

        if (storedToken is null ||
            storedToken.IsRevoked)
        {
            return;
        }

        storedToken.RevokedAtUtc =
            DateTime.UtcNow;

        storedToken.RevocationReason =
            "User logged out.";

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }
    private async Task RevokeDescendantTokensAsync(
        RefreshToken reusedToken,
        CancellationToken cancellationToken)
    {
        string? replacementHash =
            reusedToken.ReplacedByTokenHash;

        var visitedHashes =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        while (!string.IsNullOrWhiteSpace(
                   replacementHash))
        {
            if (!visitedHashes.Add(replacementHash))
            {
                // Defensive protection against an accidental cycle.
                break;
            }

            var descendantToken =
                await _dbContext.RefreshTokens
                    .SingleOrDefaultAsync(
                        token =>
                            token.TokenHash ==
                            replacementHash,
                        cancellationToken);

            if (descendantToken is null)
            {
                break;
            }

            if (!descendantToken.IsRevoked)
            {
                descendantToken.RevokedAtUtc =
                    DateTime.UtcNow;

                descendantToken.RevocationReason =
                    "Revoked because refresh-token reuse was detected.";
            }

            replacementHash =
                descendantToken.ReplacedByTokenHash;
        }

    }

public async Task<LoginResponse> GetCurrentUserAsync(
    string userId,
    CancellationToken cancellationToken = default)
    {
        var user =
            await _userManager.FindByIdAsync(userId);

        if (user is null || !user.IsActive)
        {
            throw new AuthenticationFailedException(
                "The authenticated user was not found.");
        }

        var roles =
            await _userManager.GetRolesAsync(user);

        return new LoginResponse
        {
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email!,
            Roles = roles.ToList()
        };
    }
}


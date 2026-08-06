using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AssetManagement.Infrastructure.Authentication;

public sealed class JwtTokenGenerator
    : IJwtTokenGenerator
{
    private readonly JwtOptions _jwtOptions;

    public JwtTokenGenerator(
        IOptions<JwtOptions> jwtOptions)
    {
        _jwtOptions = jwtOptions.Value;
    }

    public AccessTokenResult GenerateAccessToken(
        TokenGenerationRequest request)
    {
        var now = DateTime.UtcNow;

        var expiresAtUtc = now.AddMinutes(
            _jwtOptions.AccessTokenExpirationMinutes);

        var claims = new List<Claim>
        {
            new(
                JwtRegisteredClaimNames.Sub,
                request.UserId),

            new(
                ClaimTypes.NameIdentifier,
                request.UserId),

            new(
                JwtRegisteredClaimNames.Email,
                request.Email),

            new(
                ClaimTypes.Email,
                request.Email),

            new(
                ClaimTypes.Name,
                request.FullName),

            new(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString())
        };

        foreach (var role in request.Roles)
        {
            claims.Add(
                new Claim(ClaimTypes.Role, role));
        }

        var signingKeyBytes =
            Convert.FromBase64String(
                _jwtOptions.SigningKey);

        var securityKey =
            new SymmetricSecurityKey(
                signingKeyBytes);

        var signingCredentials =
            new SigningCredentials(
                securityKey,
                SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAtUtc,
            signingCredentials: signingCredentials);

        var token =
            new JwtSecurityTokenHandler()
                .WriteToken(jwt);

        return new AccessTokenResult
        {
            Token = token,
            ExpiresAtUtc = expiresAtUtc
        };
    }
}
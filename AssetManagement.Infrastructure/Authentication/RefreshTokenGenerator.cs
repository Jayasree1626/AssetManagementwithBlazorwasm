using System.Security.Cryptography;
using System.Text;
using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Authentication;
using Microsoft.IdentityModel.Tokens;

namespace AssetManagement.Infrastructure.Authentication;

public sealed class RefreshTokenGenerator
    : IRefreshTokenGenerator
{
    public RefreshTokenGenerationResult Generate()
    {
        byte[] randomBytes =
            RandomNumberGenerator.GetBytes(64);

        string token =
            Base64UrlEncoder.Encode(randomBytes);

        string tokenHash =
            ComputeHash(token);

        return new RefreshTokenGenerationResult
        {
            Token = token,
            TokenHash = tokenHash
        };
    }

    public string ComputeHash(string token)
    {
        byte[] tokenBytes =
            Encoding.UTF8.GetBytes(token);

        byte[] hashBytes =
            SHA256.HashData(tokenBytes);

        return Convert.ToHexString(hashBytes);
    }
}
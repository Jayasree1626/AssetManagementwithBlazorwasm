using AssetManagement.Application.Authentication;

namespace AssetManagement.Application.Abstractions;

public interface IRefreshTokenGenerator
{
    RefreshTokenGenerationResult Generate();

    string ComputeHash(string token);
}
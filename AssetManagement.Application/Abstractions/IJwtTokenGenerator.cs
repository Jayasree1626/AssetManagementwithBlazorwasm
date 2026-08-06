using AssetManagement.Application.Authentication;

namespace AssetManagement.Application.Abstractions;

public interface IJwtTokenGenerator
{
    AccessTokenResult GenerateAccessToken(
        TokenGenerationRequest request);
}
namespace AssetManagement.Application.Authentication;

public sealed class TokenGenerationRequest
{
    public string UserId { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public IReadOnlyList<string> Roles { get; set; } =
        Array.Empty<string>();
}
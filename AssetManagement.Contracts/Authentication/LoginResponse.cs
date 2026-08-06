namespace AssetManagement.Contracts.Authentication;

public sealed class LoginResponse
{
    public string UserId { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public IReadOnlyList<string> Roles { get; set; } =
        Array.Empty<string>();
}
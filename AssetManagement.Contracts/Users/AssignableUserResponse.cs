namespace AssetManagement.Contracts.Users;

public sealed class AssignableUserResponse
{
    public string UserId { get; set; }
        = string.Empty;

    public string FullName { get; set; }
        = string.Empty;

    public string Email { get; set; }
        = string.Empty;
}
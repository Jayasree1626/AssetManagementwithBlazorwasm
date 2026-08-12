using Microsoft.AspNetCore.Identity;

namespace AssetManagement.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } =
        string.Empty;

    public string LastName { get; set; } =
        string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    public ICollection<RefreshToken> RefreshTokens
    { get; set; } = new List<RefreshToken>();

    public string? WindowsUserName { get; set; }

    public string? EmployeeId { get; set; }

    public string? Department { get; set; }
}
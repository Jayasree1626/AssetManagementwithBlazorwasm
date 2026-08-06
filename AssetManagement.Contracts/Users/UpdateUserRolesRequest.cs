using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Contracts.Users;

public sealed class UpdateUserRolesRequest
{
    [Required]
    [MinLength(
        1,
        ErrorMessage = "Select at least one role.")]
    public List<string> Roles { get; set; } = [];
}
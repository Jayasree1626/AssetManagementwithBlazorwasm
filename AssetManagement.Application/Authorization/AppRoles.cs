namespace AssetManagement.Application.Authorization;

public static class AppRoles
{
    public const string Admin = "Admin";

    public const string Manager = "Manager";

    public const string Employee = "Employee";

    public const string Auditor = "Auditor";

    public static readonly IReadOnlyList<string> All =
    [
        Admin,
        Manager,
        Employee,
        Auditor
    ];
}
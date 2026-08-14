namespace AssetManagement.Contracts.Departments;


/// Represents department data returned by the API
/// for dropdowns and filtering controls.

public sealed record DepartmentResponse(
    int Id,
    string Code,
    string Name);
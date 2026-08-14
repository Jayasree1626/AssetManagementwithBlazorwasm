using AssetManagement.Contracts.Departments;

namespace AssetManagement.Application.Abstractions;

/// <summary>
/// Defines department operations available
/// to the API layer.
/// </summary>
public interface IDepartmentService
{
    /// <summary>
    /// Returns active departments for dropdowns
    /// and filtering controls.
    /// </summary>
    Task<IReadOnlyList<DepartmentResponse>>
        GetActiveAsync(
            CancellationToken cancellationToken = default);
}
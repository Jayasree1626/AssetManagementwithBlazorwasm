using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions;

/// <summary>
/// Defines the database operations required for
/// creating and processing asset requests.
/// </summary>
public interface IAssetRequestRepository
{
    /// <summary>
    /// Loads an active department by its primary key.
    /// Returns null when it does not exist or is inactive.
    /// </summary>
    Task<Department?> GetActiveDepartmentByIdAsync(
        int departmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads active approver mappings configured
    /// for the selected department.
    /// </summary>
    Task<IReadOnlyList<DepartmentApprover>>
        GetActiveApproversAsync(
            int departmentId,
            CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a generated request number
    /// already exists.
    /// </summary>
    Task<bool> RequestNumberExistsAsync(
        string requestNumber,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads one asset request and its approval records
    /// for a workflow update.
    ///
    /// The returned entity must remain tracked by EF Core.
    /// </summary>
    Task<AssetRequest?> GetForApprovalAsync(
        int assetRequestId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new asset request and all child objects
    /// attached to it to EF Core's change tracker.
    /// </summary>
    Task AddAsync(
        AssetRequest assetRequest,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the request, approvals, audit records,
    /// comments and notifications in one unit of work.
    /// </summary>
    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);
}
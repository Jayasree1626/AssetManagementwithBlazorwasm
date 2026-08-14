using AssetManagement.Application.Abstractions;
using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Repositories;

/// <summary>
/// Handles EF Core database operations required
/// by the asset-request workflow.
/// </summary>
public sealed class AssetRequestRepository
    : IAssetRequestRepository
{
    private readonly AssetManagementDbContext
        _dbContext;

    public AssetRequestRepository(
        AssetManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Department?>
        GetActiveDepartmentByIdAsync(
            int departmentId,
            CancellationToken cancellationToken = default)
    {
        return await _dbContext.Departments
            .AsNoTracking()
            .SingleOrDefaultAsync(
                department =>
                    department.Id == departmentId &&
                    department.IsActive,
                cancellationToken);
    }

    public async Task<IReadOnlyList<DepartmentApprover>>
        GetActiveApproversAsync(
            int departmentId,
            CancellationToken cancellationToken = default)
    {
        return await _dbContext.DepartmentApprovers
            .AsNoTracking()
            .Where(approver =>
                approver.DepartmentId == departmentId &&
                approver.IsActive)
            .OrderBy(approver =>
                approver.Stage)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool>
        RequestNumberExistsAsync(
            string requestNumber,
            CancellationToken cancellationToken = default)
    {
        return await _dbContext.AssetRequests
            .AsNoTracking()
            .AnyAsync(
                request =>
                    request.RequestNumber ==
                        requestNumber,
                cancellationToken);
    }

    public async Task AddAsync(
        AssetRequest assetRequest,
        CancellationToken cancellationToken = default)
    {
        // Adding the root request also adds its new child
        // approvals, audits, comments and notifications.
        await _dbContext.AssetRequests.AddAsync(
            assetRequest,
            cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    public async Task<AssetRequest?> GetForApprovalAsync(
    int assetRequestId,
    CancellationToken cancellationToken = default)
    {
        return await _dbContext.AssetRequests
            // Department information is needed for audit details
            // and future department-level authorization.
            .Include(request =>
                request.Department)

            // Approval records are required to locate
            // the current stage and update its decision.
            .Include(request =>
                request.Approvals)

            .SingleOrDefaultAsync(
                request =>
                    request.Id == assetRequestId,
                cancellationToken);
    }
}
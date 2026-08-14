using AssetManagement.Application.Abstractions;
using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Repositories;

/// <summary>
/// Uses EF Core to retrieve department data
/// from SQL Server.
/// </summary>
public sealed class DepartmentRepository
    : IDepartmentRepository
{
    private readonly AssetManagementDbContext
        _dbContext;

    public DepartmentRepository(
        AssetManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Department>>
        GetActiveAsync(
            CancellationToken cancellationToken = default)
    {
        return await _dbContext.Departments
            // This is a read-only dropdown query,
            // so EF Core doesn't need change tracking.
            .AsNoTracking()

            // Inactive departments shouldn't appear
            // in new request forms.
            .Where(department =>
                department.IsActive)

            // Display departments alphabetically.
            .OrderBy(department =>
                department.Name)

            // Executes the SQL query.
            .ToListAsync(cancellationToken);
    }
}
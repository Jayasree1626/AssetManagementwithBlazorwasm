using AssetManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Data.Seed;

/// Adds the initial departments required by
/// the asset-request approval workflow.

public static class DepartmentSeeder
{
    public static async Task SeedAsync(
        AssetManagementDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        // AnyAsync sends a query to SQL Server to determine
        // whether departments have already been inserted.
        var departmentsAlreadyExist =
            await dbContext.Departments
                .AnyAsync(cancellationToken);

        // Prevents duplicate departments every time
        // the application starts.
        if (departmentsAlreadyExist)
        {
            return;
        }

        var createdAtUtc =
            DateTime.UtcNow;

        var departments =
            new List<Department>
            {
                new()
                {
                    Code = "DEV",
                    Name = "Development",
                    IsActive = true,
                    CreatedAtUtc = createdAtUtc
                },
                new()
                {
                    Code = "HR",
                    Name = "Human Resources",
                    IsActive = true,
                    CreatedAtUtc = createdAtUtc
                },
                new()
                {
                    Code = "FIN",
                    Name = "Finance",
                    IsActive = true,
                    CreatedAtUtc = createdAtUtc
                },
                new()
                {
                    Code = "IT",
                    Name = "Information Technology",
                    IsActive = true,
                    CreatedAtUtc = createdAtUtc
                }
            };

        // Marks all departments as new records
        // in EF Core's change tracker.
        await dbContext.Departments.AddRangeAsync(
            departments,
            cancellationToken);

        // Executes the INSERT statements in SQL Server.
        await dbContext.SaveChangesAsync(
            cancellationToken);
    }
}
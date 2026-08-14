using AssetManagement.Application.Abstractions;
using AssetManagement.Contracts.Departments;

namespace AssetManagement.Application.Services;

/// <summary>
/// Handles department-related application logic
/// and maps domain entities into API contracts.
/// </summary>
public sealed class DepartmentService
    : IDepartmentService
{
    private readonly IDepartmentRepository
        _departmentRepository;

    public DepartmentService(
        IDepartmentRepository departmentRepository)
    {
        _departmentRepository =
            departmentRepository;
    }

    public async Task<IReadOnlyList<DepartmentResponse>>
        GetActiveAsync(
            CancellationToken cancellationToken = default)
    {
        // Ask the repository to retrieve active
        // Department entities from SQL Server.
        var departments =
            await _departmentRepository.GetActiveAsync(
                cancellationToken);

        // Convert database/domain entities into
        // response contracts required by the client.
        return departments
            .Select(department =>
                new DepartmentResponse(
                    department.Id,
                    department.Code,
                    department.Name))
            .ToList();
    }
}
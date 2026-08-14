using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Abstractions;


/// Defines the database operations required
/// for departments.

public interface IDepartmentRepository
{
   
    /// Returns active departments ordered by name.
   
    Task<IReadOnlyList<Department>>
        GetActiveAsync(
            CancellationToken cancellationToken = default);
}
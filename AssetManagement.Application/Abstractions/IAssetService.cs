using AssetManagement.Contracts.Assets;
using AssetManagement.Contracts.Common;

namespace AssetManagement.Application.Abstractions;

public interface IAssetService
{
    Task<IReadOnlyList<AssetResponse>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<AssetResponse> CreateAsync(
        CreateAssetRequest request,
        CancellationToken cancellationToken = default);

    Task<AssetResponse?> GetByIdAsync(
    int id,
    CancellationToken cancellationToken = default);

    Task<AssetResponse?> UpdateAsync(
    int id,
    UpdateAssetRequest request,
    CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
    int id,
    CancellationToken cancellationToken = default);
    Task<PagedResult<AssetResponse>> GetPagedAsync(
    AssetQueryRequest request,
    CancellationToken cancellationToken = default);
}
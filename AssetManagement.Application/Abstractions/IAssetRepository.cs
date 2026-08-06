using AssetManagement.Domain.Entities;
using AssetManagement.Contracts.Assets;
using AssetManagement.Contracts.Common;

namespace AssetManagement.Application.Abstractions;

public interface IAssetRepository
{
    Task<IReadOnlyList<Asset>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<PagedResult<Asset>> GetPagedAsync(
    AssetQueryRequest request,
    CancellationToken cancellationToken = default);

    Task<bool> ExistsByAssetTagAsync(
        string assetTag,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        Asset asset,
        CancellationToken cancellationToken = default);
    Task<Asset?> GetByIdAsync(
    int id,
    CancellationToken cancellationToken = default);


    Task<Asset?> GetForUpdateAsync(
    int id,
    CancellationToken cancellationToken = default);

    Task<bool> AssetTagBelongsToAnotherAssetAsync(
        string assetTag,
        int currentAssetId,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);


    Task DeleteAsync(
    Asset asset,
    CancellationToken cancellationToken = default);
}
using AssetManagement.Application.Abstractions;
using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using AssetManagement.Contracts.Common;
using AssetManagement.Contracts.Assets;

namespace AssetManagement.Infrastructure.Repositories;

public sealed class AssetRepository : IAssetRepository
{
    private readonly AssetManagementDbContext _dbContext;

    public AssetRepository(
        AssetManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Asset>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Assets
            .AsNoTracking()
            .OrderBy(asset => asset.AssetTag);

        var assets = await query.ToListAsync(
            cancellationToken);

        return assets;
    }

    public async Task<bool> ExistsByAssetTagAsync(
        string assetTag,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Assets.AnyAsync(
            asset => asset.AssetTag == assetTag,
            cancellationToken);
    }

    public async Task AddAsync(
        Asset asset,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Assets.Add(asset);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    public async Task<Asset?> GetByIdAsync(
    int id,
    CancellationToken cancellationToken = default)
    {
        var asset = await _dbContext.Assets
            .AsNoTracking()
            .FirstOrDefaultAsync(
                asset => asset.Id == id,
                cancellationToken);

        return asset;
    }


    public async Task<Asset?> GetForUpdateAsync(
    int id,
    CancellationToken cancellationToken = default)
    {
        return await _dbContext.Assets
            .FirstOrDefaultAsync(
                asset => asset.Id == id,
                cancellationToken);
    }

    public async Task<bool> AssetTagBelongsToAnotherAssetAsync(
        string assetTag,
        int currentAssetId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Assets.AnyAsync(
            asset =>
                asset.AssetTag == assetTag &&
                asset.Id != currentAssetId,
            cancellationToken);
    }

    public async Task SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }



    public async Task DeleteAsync(
    Asset asset,
    CancellationToken cancellationToken = default)
    {
        _dbContext.Assets.Remove(asset);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    public async Task<PagedResult<Asset>>
    GetPagedAsync(
        AssetQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Asset> query =
            _dbContext.Assets
                .AsNoTracking();

        // Search across multiple text columns.
        if (!string.IsNullOrWhiteSpace(
                request.SearchTerm))
        {
            string searchTerm =
                request.SearchTerm.Trim();

            query = query.Where(asset =>
                asset.AssetTag.Contains(searchTerm)
                ||
                asset.Name.Contains(searchTerm)
                ||
                (asset.SerialNumber != null &&
                 asset.SerialNumber.Contains(searchTerm))
                ||
                (asset.Manufacturer != null &&
                 asset.Manufacturer.Contains(searchTerm))
                ||
                (asset.Model != null &&
                 asset.Model.Contains(searchTerm))
                ||
                (asset.Location != null &&
                 asset.Location.Contains(searchTerm)));
        }

        // Category filter.
        if (request.CategoryId.HasValue)
        {
            int categoryId =
                request.CategoryId.Value;

            query = query.Where(asset =>
                (int)asset.Category == categoryId);
        }

        // Status filter.
        if (request.StatusId.HasValue)
        {
            int statusId =
                request.StatusId.Value;

            query = query.Where(asset =>
                (int)asset.Status == statusId);
        }

        // Location filter.
        if (!string.IsNullOrWhiteSpace(
                request.Location))
        {
            string location =
                request.Location.Trim();

            query = query.Where(asset =>
                asset.Location != null &&
                asset.Location.Contains(location));
        }

        // Count after filtering but before paging.
        int totalCount =
            await query.CountAsync(
                cancellationToken);

        string sortBy =
            request.SortBy.Trim().ToLowerInvariant();

        bool descending =
            string.Equals(
                request.SortDirection,
                "desc",
                StringComparison.OrdinalIgnoreCase);

        IOrderedQueryable<Asset> orderedQuery =
            (sortBy, descending) switch
            {
                ("name", false) =>
                    query.OrderBy(asset =>
                        asset.Name),

                ("name", true) =>
                    query.OrderByDescending(asset =>
                        asset.Name),

                ("category", false) =>
                    query.OrderBy(asset =>
                        asset.Category),

                ("category", true) =>
                    query.OrderByDescending(asset =>
                        asset.Category),

                ("status", false) =>
                    query.OrderBy(asset =>
                        asset.Status),

                ("status", true) =>
                    query.OrderByDescending(asset =>
                        asset.Status),

                ("location", false) =>
                    query.OrderBy(asset =>
                        asset.Location),

                ("location", true) =>
                    query.OrderByDescending(asset =>
                        asset.Location),

                ("purchasedate", false) =>
                    query.OrderBy(asset =>
                        asset.PurchaseDate),

                ("purchasedate", true) =>
                    query.OrderByDescending(asset =>
                        asset.PurchaseDate),

                ("purchaseprice", false) =>
                    query.OrderBy(asset =>
                        asset.PurchasePrice),

                ("purchaseprice", true) =>
                    query.OrderByDescending(asset =>
                        asset.PurchasePrice),

                ("createdatutc", false) =>
                    query.OrderBy(asset =>
                        asset.CreatedAtUtc),

                ("createdatutc", true) =>
                    query.OrderByDescending(asset =>
                        asset.CreatedAtUtc),

                ("assettag", true) =>
                    query.OrderByDescending(asset =>
                        asset.AssetTag),

                _ =>
                    query.OrderBy(asset =>
                        asset.AssetTag)
            };

        int skip =
            (request.PageNumber - 1) *
            request.PageSize;

        List<Asset> items =
            await orderedQuery
                .ThenBy(asset => asset.Id)
                .Skip(skip)
                .Take(request.PageSize)
                .ToListAsync(cancellationToken);

        return new PagedResult<Asset>
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}
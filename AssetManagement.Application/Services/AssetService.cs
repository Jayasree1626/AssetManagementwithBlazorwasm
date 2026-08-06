using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Exceptions;
using AssetManagement.Contracts.Assets;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Enums;
using AssetManagement.Contracts.Common;

namespace AssetManagement.Application.Services;

public sealed class AssetService : IAssetService
{
    private readonly IAssetRepository _assetRepository;

    public AssetService(IAssetRepository assetRepository)
    {
        _assetRepository = assetRepository;
    }

    public async Task<IReadOnlyList<AssetResponse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var assets = await _assetRepository.GetAllAsync(
            cancellationToken);

        var responses = assets
            .Select(MapToResponse)
            .ToList();

        return responses;
    }


    public async Task<PagedResult<AssetResponse>>
    GetPagedAsync(
        AssetQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        PagedResult<Asset> pagedAssets =
            await _assetRepository.GetPagedAsync(
                request,
                cancellationToken);

        List<AssetResponse> responses =
            pagedAssets.Items
                .Select(MapToResponse)
                .ToList();

        return new PagedResult<AssetResponse>
        {
            Items = responses,
            PageNumber =
                pagedAssets.PageNumber,
            PageSize =
                pagedAssets.PageSize,
            TotalCount =
                pagedAssets.TotalCount
        };
    }

    public async Task<AssetResponse> CreateAsync(
        CreateAssetRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedAssetTag =
            request.AssetTag.Trim().ToUpperInvariant();

        var tagAlreadyExists =
            await _assetRepository.ExistsByAssetTagAsync(
                normalizedAssetTag,
                cancellationToken);

        if (tagAlreadyExists)
        {
            throw new ConflictException(
                $"Asset tag '{normalizedAssetTag}' already exists.");
        }

        var asset = new Asset
        {
            AssetTag = normalizedAssetTag,
            Name = request.Name.Trim(),
            Category = (AssetCategory)request.Category,
            Status = AssetStatus.Available,
            SerialNumber = NormalizeOptional(request.SerialNumber),
            Manufacturer = NormalizeOptional(request.Manufacturer),
            Model = NormalizeOptional(request.Model),
            PurchaseDate = request.PurchaseDate,
            PurchasePrice = request.PurchasePrice,
            Location = NormalizeOptional(request.Location),
            CreatedAtUtc = DateTime.UtcNow,

            // Temporary until authentication is implemented.
            CreatedByUserId = "system"
        };

        await _assetRepository.AddAsync(
            asset,
            cancellationToken);

        return MapToResponse(asset);
    }

    private static AssetResponse MapToResponse(Asset asset)
    {
        return new AssetResponse
        {
            Id = asset.Id,
            AssetTag = asset.AssetTag,
            Name = asset.Name,
            CategoryId = (int)asset.Category,
            Category = asset.Category.ToString(),
            StatusId = (int)asset.Status,
            Status = asset.Status.ToString(),
            SerialNumber = asset.SerialNumber,
            Manufacturer = asset.Manufacturer,
            Model = asset.Model,
            PurchaseDate = asset.PurchaseDate,
            PurchasePrice = asset.PurchasePrice,
            Location = asset.Location,
            CreatedAtUtc = asset.CreatedAtUtc,
            UpdatedAtUtc = asset.UpdatedAtUtc
        };
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }


    public async Task<AssetResponse?> GetByIdAsync(
    int id,
    CancellationToken cancellationToken = default)
    {
        var asset = await _assetRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (asset is null)
        {
            return null;
        }

        return MapToResponse(asset);
    }



    public async Task<AssetResponse?> UpdateAsync(
    int id,
    UpdateAssetRequest request,
    CancellationToken cancellationToken = default)
    {
        var asset = await _assetRepository.GetForUpdateAsync(
            id,
            cancellationToken);

        if (asset is null)
        {
            return null;
        }

        var normalizedAssetTag =
            request.AssetTag.Trim().ToUpperInvariant();

        var tagBelongsToAnotherAsset =
            await _assetRepository
                .AssetTagBelongsToAnotherAssetAsync(
                    normalizedAssetTag,
                    id,
                    cancellationToken);

        if (tagBelongsToAnotherAsset)
        {
            throw new ConflictException(
                $"Asset tag '{normalizedAssetTag}' already exists.");
        }

        asset.AssetTag = normalizedAssetTag;
        asset.Name = request.Name.Trim();
        asset.Category = (AssetCategory)request.Category;
        asset.SerialNumber =
            NormalizeOptional(request.SerialNumber);
        asset.Manufacturer =
            NormalizeOptional(request.Manufacturer);
        asset.Model =
            NormalizeOptional(request.Model);
        asset.PurchaseDate = request.PurchaseDate;
        asset.PurchasePrice = request.PurchasePrice;
        asset.Location =
            NormalizeOptional(request.Location);
        asset.UpdatedAtUtc = DateTime.UtcNow;

        // Temporary until authentication is implemented.
        asset.UpdatedByUserId = "system";

        await _assetRepository.SaveChangesAsync(
            cancellationToken);

        return MapToResponse(asset);
    }



    public async Task<bool> DeleteAsync(
    int id,
    CancellationToken cancellationToken = default)
    {
        var asset = await _assetRepository.GetForUpdateAsync(
            id,
            cancellationToken);

        if (asset is null)
        {
            return false;
        }

        await _assetRepository.DeleteAsync(
            asset,
            cancellationToken);

        return true;
    }
}
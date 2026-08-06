using AssetManagement.Application.Abstractions;
using AssetManagement.Application.Exceptions;
using AssetManagement.Contracts.AssetTransfers;
using AssetManagement.Domain.Entities;
using AssetManagement.Infrastructure.Data;
using AssetManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AssetManagement.Infrastructure.Services;

public sealed class AssetTransferService
    : IAssetTransferService
{
    private readonly AssetManagementDbContext
        _dbContext;

    private readonly UserManager<ApplicationUser>
        _userManager;

    public AssetTransferService(
        AssetManagementDbContext dbContext,
        UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<AssetTransferResponse>
        TransferAsync(
            int assetId,
            TransferAssetRequest request,
            string transferredByUserId,
            CancellationToken cancellationToken = default)
    {
        Asset? asset =
            await _dbContext.Assets
                .SingleOrDefaultAsync(
                    item => item.Id == assetId,
                    cancellationToken);

        if (asset is null)
        {
            throw new NotFoundException(
                $"Asset with ID '{assetId}' was not found.");
        }

        ApplicationUser? destinationUser =
            await _userManager.FindByIdAsync(
                request.ToUserId);

        if (destinationUser is null)
        {
            throw new NotFoundException(
                "The selected destination user was not found.");
        }

        if (!destinationUser.IsActive)
        {
            throw new ConflictException(
                "The selected destination user is inactive.");
        }

        string newLocation =
            request.ToLocation.Trim();

        bool sameUser =
            string.Equals(
                asset.AssignedToUserId,
                destinationUser.Id,
                StringComparison.Ordinal);

        bool sameLocation =
            string.Equals(
                asset.Location?.Trim(),
                newLocation,
                StringComparison.OrdinalIgnoreCase);

        if (sameUser && sameLocation)
        {
            throw new ConflictException(
                "The asset is already assigned to this user at this location.");
        }

        DateTime transferredAtUtc =
            DateTime.UtcNow;

        var transfer = new AssetTransfer
        {
            AssetId = asset.Id,

            // Capture previous values before changing Asset.
            FromUserId =
                asset.AssignedToUserId,

            ToUserId =
                destinationUser.Id,

            FromLocation =
                asset.Location,

            ToLocation =
                newLocation,

            TransferredAtUtc =
                transferredAtUtc,

            TransferredByUserId =
                transferredByUserId,

            Notes =
                string.IsNullOrWhiteSpace(
                    request.Notes)
                    ? null
                    : request.Notes.Trim()
        };

        // Update the current state of the asset.
        asset.AssignedToUserId =
            destinationUser.Id;

        asset.Location =
            newLocation;

        asset.UpdatedAtUtc =
            transferredAtUtc;

        asset.UpdatedByUserId =
            transferredByUserId;

        _dbContext.AssetTransfers.Add(
            transfer);

        // Both the Asset update and history insert are
        // committed atomically by one SaveChanges call.
        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return CreateResponse(
            transfer,
            asset.AssetTag);
    }

    public async Task<
        IReadOnlyList<AssetTransferResponse>>
        GetHistoryAsync(
            int assetId,
            CancellationToken cancellationToken = default)
    {
        bool assetExists =
            await _dbContext.Assets
                .AsNoTracking()
                .AnyAsync(
                    asset => asset.Id == assetId,
                    cancellationToken);

        if (!assetExists)
        {
            throw new NotFoundException(
                $"Asset with ID '{assetId}' was not found.");
        }

        return await _dbContext.AssetTransfers
            .AsNoTracking()
            .Where(transfer =>
                transfer.AssetId == assetId)
            .OrderByDescending(transfer =>
                transfer.TransferredAtUtc)
            .Select(transfer =>
                new AssetTransferResponse
                {
                    TransferId =
                        transfer.Id,

                    AssetId =
                        transfer.AssetId,

                    AssetTag =
                        transfer.Asset.AssetTag,

                    FromUserId =
                        transfer.FromUserId,

                    ToUserId =
                        transfer.ToUserId,

                    FromLocation =
                        transfer.FromLocation,

                    ToLocation =
                        transfer.ToLocation,

                    TransferredAtUtc =
                        transfer.TransferredAtUtc,

                    TransferredByUserId =
                        transfer.TransferredByUserId,

                    Notes =
                        transfer.Notes
                })
            .ToListAsync(cancellationToken);
    }

    private static AssetTransferResponse
        CreateResponse(
            AssetTransfer transfer,
            string assetTag)
    {
        return new AssetTransferResponse
        {
            TransferId = transfer.Id,
            AssetId = transfer.AssetId,
            AssetTag = assetTag,
            FromUserId = transfer.FromUserId,
            ToUserId = transfer.ToUserId,
            FromLocation = transfer.FromLocation,
            ToLocation = transfer.ToLocation,
            TransferredAtUtc =
                transfer.TransferredAtUtc,
            TransferredByUserId =
                transfer.TransferredByUserId,
            Notes = transfer.Notes
        };
    }
}
using AssetManagement.Contracts.AssetTransfers;

namespace AssetManagement.Application.Abstractions;

public interface IAssetTransferService
{
    Task<AssetTransferResponse> TransferAsync(
        int assetId,
        TransferAssetRequest request,
        string transferredByUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssetTransferResponse>>
        GetHistoryAsync(
            int assetId,
            CancellationToken cancellationToken = default);
}
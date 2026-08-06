namespace AssetManagement.Contracts.AssetTransfers;

public sealed class AssetTransferResponse
{
    public long TransferId { get; set; }

    public int AssetId { get; set; }

    public string AssetTag { get; set; }
        = string.Empty;

    public string? FromUserId { get; set; }

    public string ToUserId { get; set; }
        = string.Empty;

    public string? FromLocation { get; set; }

    public string ToLocation { get; set; }
        = string.Empty;

    public DateTime TransferredAtUtc { get; set; }

    public string TransferredByUserId { get; set; }
        = string.Empty;

    public string? Notes { get; set; }
}
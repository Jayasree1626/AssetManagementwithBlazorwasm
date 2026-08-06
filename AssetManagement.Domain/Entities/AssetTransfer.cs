namespace AssetManagement.Domain.Entities;

public sealed class AssetTransfer
{
    public long Id { get; set; }

    public int AssetId { get; set; }

    public string? FromUserId { get; set; }

    public string ToUserId { get; set; } = string.Empty;

    public string? FromLocation { get; set; }

    public string ToLocation { get; set; } = string.Empty;

    public DateTime TransferredAtUtc { get; set; }

    public string TransferredByUserId { get; set; }
        = string.Empty;

    public string? Notes { get; set; }

    public Asset Asset { get; set; } = null!;
}
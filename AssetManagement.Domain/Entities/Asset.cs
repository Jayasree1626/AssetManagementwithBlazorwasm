using AssetManagement.Domain.Enums;

namespace AssetManagement.Domain.Entities;

public sealed class Asset
{
    public int Id { get; set; }

    public string AssetTag { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public AssetCategory Category { get; set; }

    public AssetStatus Status { get; set; }

    public string? SerialNumber { get; set; }

    public string? Manufacturer { get; set; }

    public string? Model { get; set; }

    public DateOnly? PurchaseDate { get; set; }

    public decimal? PurchasePrice { get; set; }

    public string? Location { get; set; }

    public string? AssignedToUserId { get; set; }

    public ICollection<AssetTransfer> TransferHistory { get; set; }
        = new List<AssetTransfer>();

    public DateTime CreatedAtUtc { get; set; }

    public string CreatedByUserId { get; set; } = string.Empty;

    public DateTime? UpdatedAtUtc { get; set; }

    public string? UpdatedByUserId { get; set; }

    
}
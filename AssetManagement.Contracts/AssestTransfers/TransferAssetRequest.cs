using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Contracts.AssetTransfers;

public sealed class TransferAssetRequest
{
    [Required(
        ErrorMessage = "Select the destination user.")]
    public string ToUserId { get; set; }
        = string.Empty;

    [Required(
        ErrorMessage = "Destination location is required.")]
    [StringLength(
        150,
        ErrorMessage =
            "Location cannot exceed 150 characters.")]
    public string ToLocation { get; set; }
        = string.Empty;

    [StringLength(
        500,
        ErrorMessage =
            "Notes cannot exceed 500 characters.")]
    public string? Notes { get; set; }
}
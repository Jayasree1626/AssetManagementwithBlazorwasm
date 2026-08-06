using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Contracts.Assets;

public sealed class AssetQueryRequest
{
    [StringLength(
        100,
        ErrorMessage =
            "Search text cannot exceed 100 characters.")]
    public string? SearchTerm { get; set; }

    public int? CategoryId { get; set; }

    public int? StatusId { get; set; }

    [StringLength(
        150,
        ErrorMessage =
            "Location cannot exceed 150 characters.")]
    public string? Location { get; set; }

    public string SortBy { get; set; }
        = "assetTag";

    public string SortDirection { get; set; }
        = "asc";

    [Range(
        1,
        int.MaxValue,
        ErrorMessage =
            "Page number must be at least 1.")]
    public int PageNumber { get; set; } = 1;

    [Range(
        1,
        100,
        ErrorMessage =
            "Page size must be between 1 and 100.")]
    public int PageSize { get; set; } = 10;
}
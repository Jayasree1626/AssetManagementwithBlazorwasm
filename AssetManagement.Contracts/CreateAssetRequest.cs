using System.ComponentModel.DataAnnotations;
using AssetManagement.Contracts.Validation;

namespace AssetManagement.Contracts.Assets;

public sealed class CreateAssetRequest
    : IValidatableObject
{
    [Required(ErrorMessage = "Asset tag is required.")]
    [StringLength(
        30,
        MinimumLength = 3,
        ErrorMessage = "Asset tag must contain between 3 and 30 characters.")]
    [RegularExpression(
        @"^[A-Za-z0-9-]+$",
        ErrorMessage = "Asset tag can contain only letters, numbers and hyphens.")]
    public string AssetTag { get; set; } = string.Empty;

    [Required(ErrorMessage = "Asset name is required.")]
    [StringLength(
        150,
        MinimumLength = 2,
        ErrorMessage = "Asset name must contain between 2 and 150 characters.")]
    public string Name { get; set; } = string.Empty;

    [Range(
        1,
        8,
        ErrorMessage = "Select a valid asset category.")]
    public int Category { get; set; }

    [StringLength(
        100,
        ErrorMessage = "Serial number cannot exceed 100 characters.")]
    public string? SerialNumber { get; set; }

    [StringLength(
        100,
        ErrorMessage = "Manufacturer cannot exceed 100 characters.")]
    public string? Manufacturer { get; set; }

    [StringLength(
        100,
        ErrorMessage = "Model cannot exceed 100 characters.")]
    public string? Model { get; set; }

    [NotFutureDate(
    ErrorMessage = "Purchase date cannot be in the future.")]
    public DateOnly? PurchaseDate { get; set; }

    [Range(
        typeof(decimal),
        "0.01",
        "9999999999999999.99",
        ErrorMessage = "Purchase price must be greater than zero.")]
    public decimal? PurchasePrice { get; set; }

    [StringLength(
        150,
        ErrorMessage = "Location cannot exceed 150 characters.")]
    public string? Location { get; set; }


    public IEnumerable<ValidationResult> Validate(
    ValidationContext validationContext)
    {
        if (PurchasePrice.HasValue &&
            !PurchaseDate.HasValue)
        {
            yield return new ValidationResult(
                "Purchase date is required when purchase price is entered.",
                [
                    nameof(PurchaseDate),
                nameof(PurchasePrice)
                ]);
        }

        if (PurchaseDate.HasValue &&
            !PurchasePrice.HasValue)
        {
            yield return new ValidationResult(
                "Purchase price is required when purchase date is entered.",
                [
                    nameof(PurchaseDate),
                nameof(PurchasePrice)
                ]);
        }
    }
}
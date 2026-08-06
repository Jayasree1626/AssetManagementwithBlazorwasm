using System.ComponentModel.DataAnnotations;

namespace AssetManagement.Contracts.Validation;

[AttributeUsage(
    AttributeTargets.Property |
    AttributeTargets.Field |
    AttributeTargets.Parameter)]
public sealed class NotFutureDateAttribute
    : ValidationAttribute
{
    public NotFutureDateAttribute()
    {
        ErrorMessage =
            "The date cannot be in the future.";
    }

    protected override ValidationResult? IsValid(
        object? value,
        ValidationContext validationContext)
    {
        // The property is optional.
        // Another [Required] attribute should handle null
        // if the field becomes mandatory.
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is not DateOnly date)
        {
            return new ValidationResult(
                "The value is not a valid date.");
        }

        var today =
            DateOnly.FromDateTime(DateTime.UtcNow);

        if (date > today)
        {
            return new ValidationResult(
                ErrorMessage,
                [validationContext.MemberName!]);
        }

        return ValidationResult.Success;
    }
}
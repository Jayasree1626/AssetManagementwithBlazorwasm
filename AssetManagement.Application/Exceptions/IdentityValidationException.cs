namespace AssetManagement.Application.Exceptions;

public sealed class IdentityValidationException
    : Exception
{
    public IdentityValidationException(
        IReadOnlyList<string> errors)
        : base("One or more identity validation errors occurred.")
    {
        Errors = errors;
    }

    public IReadOnlyList<string> Errors { get; }
}
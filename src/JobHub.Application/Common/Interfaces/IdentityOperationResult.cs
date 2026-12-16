namespace JobHub.Application.Common.Interfaces;

public sealed record IdentityOperationResult(
    bool Succeeded,
    Guid? UserId,
    IdentitySession? Session,
    IReadOnlyCollection<string> Errors)
{
    public static IdentityOperationResult Success(Guid userId, IdentitySession? session = null) =>
        new(true, userId, session, []);

    public static IdentityOperationResult Failure(IEnumerable<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var errorList = errors.Where(error => !string.IsNullOrWhiteSpace(error)).ToArray();
        if (errorList.Length == 0)
        {
            throw new ArgumentException("At least one error is required for a failed identity operation.", nameof(errors));
        }

        return new(false, null, null, errorList);
    }
}

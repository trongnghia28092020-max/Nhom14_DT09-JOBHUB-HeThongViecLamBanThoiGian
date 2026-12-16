namespace JobHub.Application.Common.Interfaces;

public sealed record IdentitySession(
    Guid UserId,
    string Email,
    IReadOnlyCollection<string> Roles,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken)
{
    public override string ToString() =>
        $"IdentitySession {{ UserId = {UserId}, Email = {Email}, Roles = [{string.Join(", ", Roles)}], AccessToken = [REDACTED], RefreshToken = [REDACTED] }}";
}

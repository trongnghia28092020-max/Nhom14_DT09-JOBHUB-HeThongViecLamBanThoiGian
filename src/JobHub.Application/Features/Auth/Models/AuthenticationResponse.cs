using System.Text.Json.Serialization;

namespace JobHub.Application.Features.Auth.Models;

public sealed record AuthenticationResponse(
    Guid UserId,
    string Email,
    IReadOnlyCollection<string> Roles,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    [property: JsonIgnore] string RefreshToken)
{
    public override string ToString() =>
        $"AuthenticationResponse {{ UserId = {UserId}, Email = {Email}, Roles = [{string.Join(", ", Roles)}], AccessToken = [REDACTED], RefreshToken = [REDACTED] }}";
}

using System.Security.Cryptography;
using System.Text;
using JobHub.Domain.Common;

namespace JobHub.Domain.ValueObjects;

public sealed record ExpiringToken
{
    private ExpiringToken(string rawToken, string hash, DateTimeOffset expiresAt)
    {
        RawToken = rawToken;
        Hash = hash;
        ExpiresAt = expiresAt;
    }

    public string RawToken { get; }

    public string Hash { get; }

    public DateTimeOffset ExpiresAt { get; }

    public static ExpiringToken Generate(DateTimeOffset createdAt, DateTimeOffset interviewStartTime)
    {
        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        return Create(rawToken, createdAt, interviewStartTime);
    }

    public static ExpiringToken Create(
        string rawToken,
        DateTimeOffset createdAt,
        DateTimeOffset interviewStartTime)
    {
        if (string.IsNullOrWhiteSpace(rawToken) || rawToken.Length != 64 || !IsHex(rawToken))
        {
            throw new DomainException("BR-03: Token xác nhận phải gồm 64 ký tự hexadecimal.");
        }

        var createdAtUtc = createdAt.ToUniversalTime();
        var interviewStartUtc = interviewStartTime.ToUniversalTime();
        var expiresAt = Min(createdAtUtc.AddHours(48), interviewStartUtc.AddHours(-4));

        return new ExpiringToken(rawToken, ComputeSha256(rawToken), expiresAt);
    }

    public static string ComputeSha256(string rawToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public override string ToString() => $"[redacted; expires {ExpiresAt:O}]";

    private static bool IsHex(string value) =>
        value.All(character => char.IsAsciiHexDigit(character));

    private static DateTimeOffset Min(DateTimeOffset first, DateTimeOffset second) =>
        first <= second ? first : second;
}

using JobHub.Domain.Common;

namespace JobHub.Domain.ValueObjects;

public sealed record RejectReason
{
    public const int MinimumLength = 15;

    private RejectReason(string value) => Value = value;

    public string Value { get; }

    public static RejectReason Create(string? value)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length < MinimumLength)
        {
            throw new DomainException("BR-01: Lý do từ chối bắt buộc tối thiểu 15 ký tự.");
        }

        return new RejectReason(normalized);
    }

    public override string ToString() => Value;
}

namespace JobHub.Infrastructure.Persistence;

public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public OutboxMessage(string protectedPayload, DateTimeOffset createdAt)
    {
        Id = Guid.CreateVersion7();
        ProtectedPayload = protectedPayload;
        CreatedAt = createdAt.ToUniversalTime();
        NextAttemptAt = CreatedAt;
    }

    public Guid Id { get; private set; }

    public string ProtectedPayload { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset NextAttemptAt { get; private set; }

    public DateTimeOffset? LeaseExpiresAt { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }

    public int AttemptCount { get; private set; }

    public string? LastErrorCode { get; private set; }

    public void Claim(DateTimeOffset now, DateTimeOffset leaseExpiresAt)
    {
        AttemptCount++;
        LeaseExpiresAt = leaseExpiresAt.ToUniversalTime();
        LastErrorCode = null;
        NextAttemptAt = now.ToUniversalTime();
    }

    public void MarkSent(DateTimeOffset now)
    {
        SentAt = now.ToUniversalTime();
        LeaseExpiresAt = null;
        LastErrorCode = null;
    }

    public void MarkFailed(DateTimeOffset now, string errorCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        var retryMinutes = Math.Min(60, Math.Pow(2, Math.Min(AttemptCount, 6)));
        NextAttemptAt = now.ToUniversalTime().AddMinutes(retryMinutes);
        LeaseExpiresAt = null;
        LastErrorCode = errorCode;
    }
}

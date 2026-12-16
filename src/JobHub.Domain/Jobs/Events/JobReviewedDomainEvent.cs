using JobHub.Domain.Common;

namespace JobHub.Domain.Jobs.Events;

public sealed record JobReviewedDomainEvent(
    Guid JobId,
    Guid AdminId,
    JobStatus Status,
    string? RejectReason,
    DateTimeOffset OccurredAt) : IDomainEvent;

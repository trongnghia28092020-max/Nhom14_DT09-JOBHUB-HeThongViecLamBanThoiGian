using JobHub.Domain.Common;

namespace JobHub.Domain.Interviews.Events;

public sealed record InterviewTokenExpiredDomainEvent(
    Guid ScheduleId,
    Guid ApplicationId,
    DateTimeOffset OccurredAt) : IDomainEvent;

using JobHub.Domain.Common;

namespace JobHub.Domain.Interviews.Events;

public sealed record InterviewRespondedDomainEvent(
    Guid ScheduleId,
    Guid ApplicationId,
    InterviewDecision Decision,
    TokenStatus TokenStatus,
    DateTimeOffset OccurredAt) : IDomainEvent;

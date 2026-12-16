using JobHub.Domain.Common;

namespace JobHub.Domain.Interviews.Events;

public sealed record InterviewScheduledDomainEvent(
    Guid ScheduleId,
    Guid ApplicationId,
    string RawToken,
    DateTimeOffset ExpiresAt,
    DateTimeOffset OccurredAt) : IDomainEvent
{
    public override string ToString() =>
        $"InterviewScheduledDomainEvent {{ ScheduleId = {ScheduleId}, ApplicationId = {ApplicationId}, RawToken = [REDACTED], ExpiresAt = {ExpiresAt:O}, OccurredAt = {OccurredAt:O} }}";
}

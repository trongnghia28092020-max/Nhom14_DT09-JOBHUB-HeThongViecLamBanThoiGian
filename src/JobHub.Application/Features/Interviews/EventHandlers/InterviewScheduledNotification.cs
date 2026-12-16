using MediatR;

namespace JobHub.Application.Features.Interviews.EventHandlers;

public sealed record InterviewScheduledNotification(
    Guid ScheduleId,
    Guid ApplicationId,
    string RawToken,
    DateTimeOffset ExpiresAt) : INotification
{
    public override string ToString() =>
        $"InterviewScheduledNotification {{ ScheduleId = {ScheduleId}, ApplicationId = {ApplicationId}, RawToken = [REDACTED], ExpiresAt = {ExpiresAt:O} }}";
}

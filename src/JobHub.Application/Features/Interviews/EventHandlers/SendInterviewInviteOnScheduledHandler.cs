using JobHub.Application.Common.Interfaces;
using MediatR;

namespace JobHub.Application.Features.Interviews.EventHandlers;

public sealed class SendInterviewInviteOnScheduledHandler(
    IInterviewNotificationService notificationService)
    : INotificationHandler<InterviewScheduledNotification>
{
    public Task Handle(
        InterviewScheduledNotification notification,
        CancellationToken cancellationToken) =>
        notificationService.SendInterviewInviteAsync(
            notification.ScheduleId,
            notification.ApplicationId,
            notification.RawToken,
            notification.ExpiresAt,
            cancellationToken);
}

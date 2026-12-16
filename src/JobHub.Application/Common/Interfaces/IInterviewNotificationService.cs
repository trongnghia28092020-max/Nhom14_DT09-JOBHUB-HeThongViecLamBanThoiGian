namespace JobHub.Application.Common.Interfaces;

public interface IInterviewNotificationService
{
    Task SendInterviewInviteAsync(
        Guid scheduleId,
        Guid applicationId,
        string rawToken,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken);
}

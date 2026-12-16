using System.Text.Json;
using JobHub.Application.Common.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using JobHub.Infrastructure.Identity;
using JobHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace JobHub.Infrastructure.Email;

internal sealed class InterviewNotificationService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IOptions<FrontendOptions> frontendOptions,
    IDataProtectionProvider protectionProvider,
    TimeProvider timeProvider) : IInterviewNotificationService
{
    private readonly IDataProtector _protector = protectionProvider.CreateProtector("JobHub.Outbox.Email.v1");

    public async Task SendInterviewInviteAsync(
        Guid scheduleId,
        Guid applicationId,
        string rawToken,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        var application = await dbContext.Applications
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == applicationId, cancellationToken)
            ?? throw new InvalidOperationException($"Application {applicationId} was not found for interview notification.");
        var student = await userManager.FindByIdAsync(application.StudentId.ToString())
            ?? throw new InvalidOperationException($"Student {application.StudentId} was not found for interview notification.");
        if (string.IsNullOrWhiteSpace(student.Email))
        {
            throw new InvalidOperationException($"Student {application.StudentId} has no email address.");
        }

        var baseUrl = frontendOptions.Value.InterviewConfirmationUrl.TrimEnd('/');
        var separator = baseUrl.Contains('?', StringComparison.Ordinal) ? "&" : "?";
        var confirmationUrl = $"{baseUrl}{separator}scheduleId={Uri.EscapeDataString(scheduleId.ToString())}"
            + $"&token={Uri.EscapeDataString(rawToken)}";
        var body = $"You have been invited to an interview.\r\n\r\n"
            + $"Confirm or respond using this link: {confirmationUrl}\r\n"
            + $"This link expires at {expiresAt.UtcDateTime:O} UTC.";

        var payload = JsonSerializer.Serialize(new EmailPayload(
            student.Email,
            "JobHub interview invitation",
            body));
        dbContext.OutboxMessages.Add(new OutboxMessage(
            _protector.Protect(payload),
            timeProvider.GetUtcNow()));
    }
}

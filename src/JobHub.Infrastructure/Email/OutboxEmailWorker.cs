using System.Security.Cryptography;
using System.Text.Json;
using JobHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.DataProtection;

namespace JobHub.Infrastructure.Email;

internal sealed class OutboxEmailWorker(
    IServiceScopeFactory scopeFactory,
    IDataProtectionProvider protectionProvider,
    TimeProvider timeProvider,
    ILogger<OutboxEmailWorker> logger) : BackgroundService
{
    private readonly IDataProtector _protector = protectionProvider.CreateProtector("JobHub.Outbox.Email.v1");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do
        {
            var processed = await TrySendOneAsync(stoppingToken);
            if (!processed)
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
        }
        while (!stoppingToken.IsCancellationRequested);
    }

    private async Task<bool> TrySendOneAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var now = timeProvider.GetUtcNow();
        var message = await dbContext.OutboxMessages
            .Where(item => item.SentAt == null
                && item.NextAttemptAt <= now
                && (item.LeaseExpiresAt == null || item.LeaseExpiresAt <= now))
            .OrderBy(item => item.NextAttemptAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (message is null)
        {
            return false;
        }

        message.Claim(now, now.AddMinutes(5));
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogDebug("Another worker claimed outbox message {OutboxMessageId}.", message.Id);
            return true;
        }

        try
        {
            var payloadJson = _protector.Unprotect(message.ProtectedPayload);
            var payload = JsonSerializer.Deserialize<EmailPayload>(payloadJson)
                ?? throw new InvalidOperationException("The protected outbox payload is empty.");
            var sender = scope.ServiceProvider.GetRequiredService<SmtpEmailSender>();
            await sender.SendAsync(payload.Recipient, payload.Subject, payload.Body, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            message.MarkFailed(timeProvider.GetUtcNow(), exception.GetType().Name);
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogWarning(
                "Outbox email delivery failed for message {OutboxMessageId}; retry scheduled. Error type: {ErrorType}.",
                message.Id,
                exception.GetType().Name);
            return true;
        }

        message.MarkSent(timeProvider.GetUtcNow());
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(
                "Email was delivered for outbox message {OutboxMessageId}, but delivery status could not be saved. Error type: {ErrorType}.",
                message.Id,
                exception.GetType().Name);
        }

        return true;
    }
}

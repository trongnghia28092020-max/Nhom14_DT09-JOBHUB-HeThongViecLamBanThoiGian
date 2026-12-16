namespace JobHub.Infrastructure.Email;

internal sealed record EmailPayload(string Recipient, string Subject, string Body);

using JobHub.Domain.Common;

namespace JobHub.Domain.Applications.Events;

public sealed record ApplicationStatusChangedEvent(
    Guid ApplicationId,
    ApplicationStatus FromStatus,
    ApplicationStatus ToStatus,
    Guid ActorId,
    string? Note,
    DateTimeOffset OccurredAt) : IDomainEvent;

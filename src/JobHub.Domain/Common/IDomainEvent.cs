namespace JobHub.Domain.Common;

public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}

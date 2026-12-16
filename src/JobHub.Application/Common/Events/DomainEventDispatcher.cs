using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Interviews.EventHandlers;
using JobHub.Domain.Applications.Events;
using JobHub.Domain.Common;
using JobHub.Domain.Interviews.Events;
using JobHub.Domain.Jobs.Events;
using MediatR;

namespace JobHub.Application.Common.Events;

public sealed class DomainEventDispatcher(IPublisher publisher) : IDomainEventDispatcher
{
    public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken) =>
        domainEvent switch
        {
            JobReviewedDomainEvent jobReviewed =>
                publisher.Publish(new DomainEventNotification<JobReviewedDomainEvent>(jobReviewed), cancellationToken),
            ApplicationStatusChangedEvent statusChanged =>
                publisher.Publish(new DomainEventNotification<ApplicationStatusChangedEvent>(statusChanged), cancellationToken),
            InterviewScheduledDomainEvent interviewScheduled =>
                publisher.Publish(
                    new InterviewScheduledNotification(
                        interviewScheduled.ScheduleId,
                        interviewScheduled.ApplicationId,
                        interviewScheduled.RawToken,
                        interviewScheduled.ExpiresAt),
                    cancellationToken),
            InterviewRespondedDomainEvent interviewResponded =>
                publisher.Publish(
                    new DomainEventNotification<InterviewRespondedDomainEvent>(interviewResponded),
                    cancellationToken),
            InterviewTokenExpiredDomainEvent interviewExpired =>
                publisher.Publish(
                    new DomainEventNotification<InterviewTokenExpiredDomainEvent>(interviewExpired),
                    cancellationToken),
            _ => throw new NotSupportedException(
                $"No notification mapping exists for domain event {domainEvent.GetType().FullName}.")
        };
}

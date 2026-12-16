using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Interviews.Models;
using JobHub.Domain.Applications;
using JobHub.Domain.Interviews;
using JobHub.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Interviews.RespondInterviewLink;

public sealed class RespondInterviewLinkCommandHandler(
    IApplicationDbContext dbContext,
    TimeProvider timeProvider)
    : IRequestHandler<RespondInterviewLinkCommand, RespondInterviewResponse>
{
    public async Task<RespondInterviewResponse> Handle(
        RespondInterviewLinkCommand request,
        CancellationToken cancellationToken)
    {
        var tokenHash = ExpiringToken.ComputeSha256(request.Token);
        var schedule = await dbContext.InterviewSchedules
            .SingleOrDefaultAsync(
                candidate => candidate.ConfirmTokenHash == tokenHash,
                cancellationToken)
            ?? throw new NotFoundException("Interview confirmation link was not found.");
        var application = await dbContext.Applications
            .SingleOrDefaultAsync(
                candidate => candidate.Id == schedule.ApplicationId,
                cancellationToken)
            ?? throw new NotFoundException("Interview application was not found.");
        var now = timeProvider.GetUtcNow();

        if (schedule.TokenStatus == TokenStatus.Active && now >= schedule.ExpiresAt)
        {
            schedule.MarkExpired(now);
            await dbContext.SaveChangesAsync(cancellationToken);
            return new RespondInterviewResponse(
                schedule.TokenStatus,
                application.CurrentStatus,
                IsExpired: true);
        }

        if (schedule.TokenStatus != TokenStatus.Active)
        {
            throw new UnprocessableEntityException("BR-03: This interview link has already been used or is no longer active.");
        }

        switch (request.Decision)
        {
            case "CONFIRM":
                schedule.Confirm(now);
                application.TransitionTo(
                    ApplicationStatus.InterviewConfirmed,
                    application.StudentId,
                    "Student confirmed interview",
                    now);
                break;
            case "DECLINE":
                schedule.Decline(now);
                application.TransitionTo(
                    ApplicationStatus.Rejected,
                    application.StudentId,
                    request.Reason,
                    now);
                break;
            case "RESCHEDULE":
                schedule.RequestReschedule(request.ProposedSlots!, now);
                break;
            default:
                throw new UnprocessableEntityException("Unsupported interview response.");
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new RespondInterviewResponse(
            schedule.TokenStatus,
            application.CurrentStatus,
            IsExpired: false);
    }
}

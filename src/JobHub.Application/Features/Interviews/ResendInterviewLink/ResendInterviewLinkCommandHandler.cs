using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Interviews.Models;
using JobHub.Application.Features.Interviews.ScheduleInterview;
using JobHub.Domain.Interviews;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Interviews.ResendInterviewLink;

public sealed class ResendInterviewLinkCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<ResendInterviewLinkCommand, InterviewScheduleResponse>
{
    public async Task<InterviewScheduleResponse> Handle(
        ResendInterviewLinkCommand request,
        CancellationToken cancellationToken)
    {
        var employerId = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated employer is required.");
        var application = await dbContext.Applications
            .SingleOrDefaultAsync(
                candidate => candidate.Id == request.ApplicationId,
                cancellationToken)
            ?? throw new NotFoundException("Application was not found.");
        var ownsJob = await dbContext.Jobs
            .AsNoTracking()
            .AnyAsync(
                job => job.Id == application.JobId && job.EmployerId == employerId,
                cancellationToken);
        if (!ownsJob)
        {
            throw new NotFoundException("Application was not found.");
        }

        var previousSchedule = await dbContext.InterviewSchedules
            .Where(schedule => schedule.ApplicationId == application.Id)
            .OrderByDescending(schedule => schedule.CreatedAt)
            .ThenByDescending(schedule => schedule.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Interview schedule was not found.");

        var now = timeProvider.GetUtcNow();
        var mode = ScheduleInterviewCommandHandler.ParseMode(request.Mode);
        var replacement = previousSchedule.TokenStatus switch
        {
            TokenStatus.Expired => previousSchedule.ResendAfterExpiry(
                application,
                request.StartTime,
                request.DurationMins,
                mode,
                request.LocationOrLink,
                request.InterviewerContact,
                now),
            TokenStatus.RescheduleRequested => previousSchedule.ScheduleAfterReschedule(
                application,
                request.StartTime,
                request.DurationMins,
                mode,
                request.LocationOrLink,
                request.InterviewerContact,
                now),
            _ => throw new UnprocessableEntityException(
                "BR-03: A new invitation can only replace an expired or reschedule-requested link.")
        };

        dbContext.InterviewSchedules.Add(replacement);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ScheduleInterviewCommandHandler.ToResponse(replacement);
    }
}

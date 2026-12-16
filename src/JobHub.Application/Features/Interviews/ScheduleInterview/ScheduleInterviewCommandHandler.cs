using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Interviews.Models;
using JobHub.Domain.Applications;
using JobHub.Domain.Interviews;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Interviews.ScheduleInterview;

public sealed class ScheduleInterviewCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<ScheduleInterviewCommand, InterviewScheduleResponse>
{
    public async Task<InterviewScheduleResponse> Handle(
        ScheduleInterviewCommand request,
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

        var mode = ParseMode(request.Mode);
        var now = timeProvider.GetUtcNow();
        var schedule = InterviewSchedule.Schedule(
            application,
            request.StartTime,
            request.DurationMins,
            mode,
            request.LocationOrLink,
            request.InterviewerContact,
            now);

        application.TransitionTo(
            ApplicationStatus.InterviewInvited,
            employerId,
            "Interview invitation sent",
            now);
        dbContext.InterviewSchedules.Add(schedule);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(schedule);
    }

    internal static InterviewMode ParseMode(string mode) =>
        mode switch
        {
            "ONLINE" => InterviewMode.Online,
            "OFFLINE" => InterviewMode.Offline,
            _ => throw new UnprocessableEntityException("Interview mode must be ONLINE or OFFLINE.")
        };

    internal static InterviewScheduleResponse ToResponse(InterviewSchedule schedule) =>
        new(
            schedule.Id,
            schedule.ApplicationId,
            schedule.StartTime,
            schedule.DurationMins,
            schedule.Mode,
            schedule.LocationOrLink,
            schedule.ExpiresAt,
            schedule.TokenStatus);
}

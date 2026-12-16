using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Common.Models;
using JobHub.Application.Features.Applications.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Applications.GetStudentApplications;

public sealed class GetStudentApplicationsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetStudentApplicationsQuery, PagedResponse<StudentApplicationDto>>
{
    public async Task<PagedResponse<StudentApplicationDto>> Handle(
        GetStudentApplicationsQuery request,
        CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated student is required.");
        var applications = dbContext.Applications
            .AsNoTracking()
            .Where(application => application.StudentId == studentId);
        var totalCount = await applications.CountAsync(cancellationToken);
        var page = await applications
            .OrderByDescending(application => application.CreatedAt)
            .ThenBy(application => application.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(application => new
            {
                application.Id,
                application.JobId,
                application.CvUrl,
                application.AvailableShifts,
                application.IntroductionMessage,
                application.CurrentStatus,
                application.RejectReason,
                application.CreatedAt,
                application.ReviewedAt
            })
            .ToListAsync(cancellationToken);

        if (page.Count == 0)
        {
            return new PagedResponse<StudentApplicationDto>(
                [],
                request.Page,
                request.PageSize,
                totalCount);
        }

        var jobIds = page.Select(application => application.JobId).Distinct().ToArray();
        var jobs = await dbContext.Jobs
            .AsNoTracking()
            .Where(job => jobIds.Contains(job.Id))
            .Select(job => new
            {
                job.Id,
                job.Title,
                job.WorkLocation,
                job.ShiftType
            })
            .ToDictionaryAsync(job => job.Id, cancellationToken);

        var applicationIds = page.Select(application => application.Id).ToArray();
        var interviews = await dbContext.InterviewSchedules
            .AsNoTracking()
            .Where(interview => applicationIds.Contains(interview.ApplicationId))
            .OrderByDescending(interview => interview.CreatedAt)
            .ThenByDescending(interview => interview.Id)
            .ToListAsync(cancellationToken);
        var latestInterviews = interviews
            .GroupBy(interview => interview.ApplicationId)
            .ToDictionary(group => group.Key, group => group.First());

        var items = page.Select(application =>
        {
            if (!jobs.TryGetValue(application.JobId, out var job))
            {
                throw new NotFoundException("A job associated with an application was not found.");
            }

            var latestInterview = latestInterviews.GetValueOrDefault(application.Id);
            return new StudentApplicationDto(
                application.Id,
                application.JobId,
                job.Title,
                job.WorkLocation,
                job.ShiftType,
                application.CvUrl,
                application.AvailableShifts,
                application.IntroductionMessage,
                application.CurrentStatus,
                application.RejectReason,
                application.CreatedAt,
                application.ReviewedAt,
                latestInterview is null
                    ? null
                    : new StudentInterviewDto(
                        latestInterview.Id,
                        latestInterview.StartTime,
                        latestInterview.DurationMins,
                        latestInterview.Mode,
                        latestInterview.LocationOrLink,
                        latestInterview.ExpiresAt,
                        latestInterview.TokenStatus));
        }).ToArray();

        return new PagedResponse<StudentApplicationDto>(
            items,
            request.Page,
            request.PageSize,
            totalCount);
    }
}

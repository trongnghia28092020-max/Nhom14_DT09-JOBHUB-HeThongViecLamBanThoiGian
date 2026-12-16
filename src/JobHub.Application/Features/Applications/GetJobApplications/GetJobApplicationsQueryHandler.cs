using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Common.Models;
using JobHub.Application.Features.Applications.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Applications.GetJobApplications;

public sealed class GetJobApplicationsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetJobApplicationsQuery, PagedResponse<ApplicationSummaryDto>>
{
    public async Task<PagedResponse<ApplicationSummaryDto>> Handle(
        GetJobApplicationsQuery request,
        CancellationToken cancellationToken)
    {
        var employerId = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated employer is required.");
        var ownsJob = await dbContext.Jobs
            .AsNoTracking()
            .AnyAsync(
                job => job.Id == request.JobId && job.EmployerId == employerId,
                cancellationToken);
        if (!ownsJob)
        {
            throw new NotFoundException("Job posting was not found.");
        }

        var applications = dbContext.Applications
            .AsNoTracking()
            .Where(application => application.JobId == request.JobId);
        var totalCount = await applications.CountAsync(cancellationToken);
        var applicationEntities = await applications
            .OrderByDescending(application => application.CreatedAt)
            .ThenBy(application => application.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);
        var items = applicationEntities
            .Select(application => new ApplicationSummaryDto(
                application.Id,
                application.JobId,
                application.StudentId,
                application.CvUrl,
                application.AvailableShifts,
                application.IntroductionMessage,
                application.CurrentStatus,
                application.RejectReason,
                application.CreatedAt,
                application.ReviewedAt))
            .ToArray();

        return new PagedResponse<ApplicationSummaryDto>(items, request.Page, request.PageSize, totalCount);
    }
}

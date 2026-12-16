using JobHub.Application.Common.Interfaces;
using JobHub.Application.Common.Models;
using JobHub.Application.Features.Jobs.Models;
using JobHub.Domain.Jobs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Jobs.GetModerationQueue;

public sealed class GetModerationQueueQueryHandler(IApplicationDbContext dbContext)
    : IRequestHandler<GetModerationQueueQuery, PagedResponse<JobSummaryDto>>
{
    public async Task<PagedResponse<JobSummaryDto>> Handle(
        GetModerationQueueQuery request,
        CancellationToken cancellationToken)
    {
        var pendingJobs = dbContext.Jobs
            .AsNoTracking()
            .Where(job => job.Status == JobStatus.Pending);
        var totalCount = await pendingJobs.CountAsync(cancellationToken);
        var items = await pendingJobs
            .OrderBy(job => job.UpdatedAt)
            .ThenBy(job => job.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(job => new JobSummaryDto(
                job.Id,
                job.EmployerId,
                job.Title,
                job.Description,
                job.ShiftType,
                job.SalaryMin,
                job.SalaryMax,
                job.WorkLocation,
                job.Headcount,
                job.HiredCount,
                job.Status,
                job.ApprovedAt,
                job.ExpireDate))
            .ToListAsync(cancellationToken);

        return new PagedResponse<JobSummaryDto>(items, request.Page, request.PageSize, totalCount);
    }
}

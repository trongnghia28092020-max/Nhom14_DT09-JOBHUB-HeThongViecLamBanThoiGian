using JobHub.Application.Common.Interfaces;
using JobHub.Application.Common.Models;
using JobHub.Application.Features.Jobs.Models;
using JobHub.Domain.Jobs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Jobs.GetPublicJobs;

public sealed class GetPublicJobsQueryHandler(
    IApplicationDbContext dbContext,
    TimeProvider timeProvider)
    : IRequestHandler<GetPublicJobsQuery, PagedResponse<JobSummaryDto>>
{
    public async Task<PagedResponse<JobSummaryDto>> Handle(
        GetPublicJobsQuery request,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var jobs = dbContext.Jobs
            .AsNoTracking()
            .Where(job =>
                job.Status == JobStatus.Approved
                && job.ApprovedAt <= now
                && job.ExpireDate >= now
                && job.HiredCount < job.Headcount);

        if (!string.IsNullOrWhiteSpace(request.Shift))
        {
            var shift = request.Shift.Trim().ToLower();
            jobs = jobs.Where(job => job.ShiftType.ToLower() == shift);
        }

        if (!string.IsNullOrWhiteSpace(request.District))
        {
            var district = request.District.Trim().ToLower();
            jobs = jobs.Where(job => job.WorkLocation.ToLower().Contains(district));
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            jobs = jobs.Where(job =>
                job.Title.ToLower().Contains(search)
                || job.Description.ToLower().Contains(search));
        }

        if (request.MinSalary is { } minSalary)
        {
            jobs = jobs.Where(job => job.SalaryMax >= minSalary);
        }

        if (request.MaxSalary is { } maxSalary)
        {
            jobs = jobs.Where(job => job.SalaryMin <= maxSalary);
        }

        var totalCount = await jobs.CountAsync(cancellationToken);
        var items = await jobs
            .OrderByDescending(job => job.ApprovedAt)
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

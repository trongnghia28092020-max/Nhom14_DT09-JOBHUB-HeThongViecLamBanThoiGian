using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Common.Models;
using JobHub.Application.Features.Jobs.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Jobs.GetEmployerJobs;

public sealed class GetEmployerJobsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetEmployerJobsQuery, PagedResponse<JobSummaryDto>>
{
    public async Task<PagedResponse<JobSummaryDto>> Handle(
        GetEmployerJobsQuery request,
        CancellationToken cancellationToken)
    {
        var employerId = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated employer is required.");
        var jobs = dbContext.Jobs
            .AsNoTracking()
            .Where(job => job.EmployerId == employerId);
        var totalCount = await jobs.CountAsync(cancellationToken);
        var items = await jobs
            .OrderByDescending(job => job.CreatedAt)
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

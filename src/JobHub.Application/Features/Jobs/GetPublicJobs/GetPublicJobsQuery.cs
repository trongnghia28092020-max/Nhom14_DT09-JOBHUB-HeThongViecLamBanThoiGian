using JobHub.Application.Common.Interfaces;
using JobHub.Application.Common.Models;
using JobHub.Application.Features.Jobs.Models;

namespace JobHub.Application.Features.Jobs.GetPublicJobs;

public sealed record GetPublicJobsQuery(
    string? Shift = null,
    string? District = null,
    string? Search = null,
    decimal? MinSalary = null,
    decimal? MaxSalary = null,
    int Page = 1,
    int PageSize = 20)
    : IQuery<PagedResponse<JobSummaryDto>>;

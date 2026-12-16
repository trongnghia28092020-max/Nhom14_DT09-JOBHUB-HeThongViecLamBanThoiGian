using JobHub.Application.Common.Interfaces;
using JobHub.Application.Common.Models;
using JobHub.Application.Features.Jobs.Models;

namespace JobHub.Application.Features.Jobs.GetEmployerJobs;

public sealed record GetEmployerJobsQuery(int Page = 1, int PageSize = 20)
    : IQuery<PagedResponse<JobSummaryDto>>;

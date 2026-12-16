using JobHub.Application.Common.Interfaces;
using JobHub.Application.Common.Models;
using JobHub.Application.Features.Jobs.Models;

namespace JobHub.Application.Features.Jobs.GetModerationQueue;

public sealed record GetModerationQueueQuery(int Page = 1, int PageSize = 20)
    : IQuery<PagedResponse<JobSummaryDto>>;

using JobHub.Domain.Jobs;

namespace JobHub.Application.Features.Jobs.Models;

public sealed record JobMutationResponse(
    Guid JobId,
    JobStatus Status,
    string? RejectReason);

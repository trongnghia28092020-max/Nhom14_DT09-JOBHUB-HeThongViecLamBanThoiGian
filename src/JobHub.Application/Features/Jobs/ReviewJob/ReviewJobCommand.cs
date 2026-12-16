using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Jobs.Models;

namespace JobHub.Application.Features.Jobs.ReviewJob;

public sealed record ReviewJobCommand(
    Guid JobId,
    ReviewAction Action,
    string? RejectReason)
    : ICommand<JobMutationResponse>;

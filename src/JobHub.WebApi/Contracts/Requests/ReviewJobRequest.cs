using JobHub.Application.Features.Jobs;

namespace JobHub.WebApi.Contracts.Requests;

public sealed record ReviewJobRequest(ReviewAction Action, string? RejectReason);

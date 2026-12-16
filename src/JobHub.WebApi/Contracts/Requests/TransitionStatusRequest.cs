using JobHub.Domain.Applications;

namespace JobHub.WebApi.Contracts.Requests;

public sealed record TransitionStatusRequest(ApplicationStatus TargetStatus, string? Note);

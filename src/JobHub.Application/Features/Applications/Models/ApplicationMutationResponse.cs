using JobHub.Domain.Applications;

namespace JobHub.Application.Features.Applications.Models;

public sealed record ApplicationMutationResponse(
    Guid ApplicationId,
    ApplicationStatus CurrentStatus,
    string? RejectReason);

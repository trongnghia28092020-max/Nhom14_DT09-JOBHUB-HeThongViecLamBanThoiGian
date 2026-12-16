using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Applications.Models;
using JobHub.Domain.Applications;

namespace JobHub.Application.Features.Applications.TransitionApplicationStatus;

public sealed record TransitionStatusCommand(
    Guid ApplicationId,
    ApplicationStatus TargetStatus,
    string? Note)
    : ICommand<ApplicationMutationResponse>;

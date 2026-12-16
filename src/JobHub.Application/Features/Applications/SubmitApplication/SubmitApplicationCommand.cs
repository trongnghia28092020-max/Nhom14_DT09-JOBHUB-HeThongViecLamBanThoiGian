using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Applications.Models;

namespace JobHub.Application.Features.Applications.SubmitApplication;

public sealed record SubmitApplicationCommand(
    Guid JobId,
    string CvUrl,
    IReadOnlyCollection<string> AvailableShifts,
    string? IntroductionMessage)
    : ICommand<ApplicationMutationResponse>;

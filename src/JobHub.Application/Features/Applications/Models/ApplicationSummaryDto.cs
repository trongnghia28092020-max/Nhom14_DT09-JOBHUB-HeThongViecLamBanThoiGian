using JobHub.Domain.Applications;

namespace JobHub.Application.Features.Applications.Models;

public sealed record ApplicationSummaryDto(
    Guid ApplicationId,
    Guid JobId,
    Guid StudentId,
    string CvUrl,
    IReadOnlyCollection<string> AvailableShifts,
    string? IntroductionMessage,
    ApplicationStatus CurrentStatus,
    string? RejectReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt);

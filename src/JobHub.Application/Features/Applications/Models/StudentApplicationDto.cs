using JobHub.Domain.Applications;

namespace JobHub.Application.Features.Applications.Models;

public sealed record StudentApplicationDto(
    Guid ApplicationId,
    Guid JobId,
    string JobTitle,
    string WorkLocation,
    string ShiftType,
    string CvUrl,
    IReadOnlyCollection<string> AvailableShifts,
    string? IntroductionMessage,
    ApplicationStatus CurrentStatus,
    string? RejectReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt,
    StudentInterviewDto? LatestInterview);

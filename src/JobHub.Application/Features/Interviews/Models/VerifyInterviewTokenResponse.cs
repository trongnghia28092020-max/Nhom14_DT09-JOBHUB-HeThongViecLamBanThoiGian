using JobHub.Domain.Applications;
using JobHub.Domain.Interviews;

namespace JobHub.Application.Features.Interviews.Models;

public sealed record VerifyInterviewTokenResponse(
    Guid ScheduleId,
    Guid ApplicationId,
    DateTimeOffset StartTime,
    int DurationMins,
    InterviewMode Mode,
    string LocationOrLink,
    DateTimeOffset ExpiresAt,
    TokenStatus TokenStatus,
    ApplicationStatus ApplicationStatus,
    bool CanRespond);

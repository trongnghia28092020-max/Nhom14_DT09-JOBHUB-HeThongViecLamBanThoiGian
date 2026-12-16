using JobHub.Domain.Interviews;

namespace JobHub.Application.Features.Applications.Models;

public sealed record StudentInterviewDto(
    Guid ScheduleId,
    DateTimeOffset StartTime,
    int DurationMins,
    InterviewMode Mode,
    string LocationOrLink,
    DateTimeOffset ExpiresAt,
    TokenStatus TokenStatus);

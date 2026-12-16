using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Interviews.Models;

namespace JobHub.Application.Features.Interviews.ScheduleInterview;

public sealed record ScheduleInterviewCommand(
    Guid ApplicationId,
    DateTimeOffset StartTime,
    int DurationMins,
    string Mode,
    string LocationOrLink,
    string? InterviewerContact)
    : ICommand<InterviewScheduleResponse>;

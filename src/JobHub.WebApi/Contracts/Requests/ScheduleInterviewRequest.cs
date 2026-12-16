namespace JobHub.WebApi.Contracts.Requests;

public sealed record ScheduleInterviewRequest(
    DateTimeOffset StartTime,
    int DurationMins,
    string Mode,
    string LocationOrLink,
    string? InterviewerContact);

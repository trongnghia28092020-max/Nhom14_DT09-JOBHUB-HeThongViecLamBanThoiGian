namespace JobHub.WebApi.Contracts.Requests;

public sealed record ResendInterviewLinkRequest(
    DateTimeOffset StartTime,
    int DurationMins,
    string Mode,
    string LocationOrLink,
    string? InterviewerContact);

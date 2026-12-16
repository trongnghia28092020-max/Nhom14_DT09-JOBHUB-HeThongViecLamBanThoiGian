namespace JobHub.WebApi.Contracts.Requests;

public sealed record RespondInterviewRequest(
    string Decision,
    string? Reason,
    IReadOnlyCollection<DateTimeOffset>? ProposedSlots);

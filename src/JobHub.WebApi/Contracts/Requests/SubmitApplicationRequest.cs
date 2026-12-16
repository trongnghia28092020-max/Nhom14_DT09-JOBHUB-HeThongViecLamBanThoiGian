namespace JobHub.WebApi.Contracts.Requests;

public sealed record SubmitApplicationRequest(
    string CvUrl,
    IReadOnlyCollection<string> AvailableShifts,
    string? IntroductionMessage);

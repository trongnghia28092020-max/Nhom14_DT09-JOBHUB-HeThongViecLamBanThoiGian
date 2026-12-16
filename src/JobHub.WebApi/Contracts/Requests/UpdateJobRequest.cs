namespace JobHub.WebApi.Contracts.Requests;

public sealed record UpdateJobRequest(
    string Title,
    string Description,
    string ShiftType,
    decimal SalaryMin,
    decimal SalaryMax,
    string WorkLocation,
    int Headcount,
    DateTimeOffset ExpireDate,
    bool SubmitForReview = false);

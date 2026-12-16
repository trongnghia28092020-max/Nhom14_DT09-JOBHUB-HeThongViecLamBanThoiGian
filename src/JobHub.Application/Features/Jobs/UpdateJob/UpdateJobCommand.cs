using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Jobs.Models;

namespace JobHub.Application.Features.Jobs.UpdateJob;

public sealed record UpdateJobCommand(
    Guid JobId,
    string Title,
    string Description,
    string ShiftType,
    decimal SalaryMin,
    decimal SalaryMax,
    string WorkLocation,
    int Headcount,
    DateTimeOffset ExpireDate,
    bool SubmitForReview = false)
    : ICommand<JobMutationResponse>;

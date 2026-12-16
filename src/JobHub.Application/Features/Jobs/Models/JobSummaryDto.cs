using JobHub.Domain.Jobs;

namespace JobHub.Application.Features.Jobs.Models;

public sealed record JobSummaryDto(
    Guid Id,
    Guid EmployerId,
    string Title,
    string Description,
    string ShiftType,
    decimal SalaryMin,
    decimal SalaryMax,
    string WorkLocation,
    int Headcount,
    int HiredCount,
    JobStatus Status,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset ExpireDate);

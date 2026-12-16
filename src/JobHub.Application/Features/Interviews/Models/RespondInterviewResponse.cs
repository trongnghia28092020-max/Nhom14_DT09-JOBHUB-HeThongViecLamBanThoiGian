using JobHub.Domain.Applications;
using JobHub.Domain.Interviews;

namespace JobHub.Application.Features.Interviews.Models;

public sealed record RespondInterviewResponse(
    TokenStatus TokenStatus,
    ApplicationStatus ApplicationStatus,
    bool IsExpired);

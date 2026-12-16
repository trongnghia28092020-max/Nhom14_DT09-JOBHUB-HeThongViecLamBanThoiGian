using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Interviews.Models;
using JobHub.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Interviews.VerifyInterviewToken;

public sealed class VerifyInterviewTokenQueryHandler(
    IApplicationDbContext dbContext,
    TimeProvider timeProvider)
    : IRequestHandler<VerifyInterviewTokenQuery, VerifyInterviewTokenResponse>
{
    public async Task<VerifyInterviewTokenResponse> Handle(
        VerifyInterviewTokenQuery request,
        CancellationToken cancellationToken)
    {
        var tokenHash = ExpiringToken.ComputeSha256(request.Token);
        var schedule = await dbContext.InterviewSchedules
            .SingleOrDefaultAsync(
                candidate => candidate.ConfirmTokenHash == tokenHash,
                cancellationToken)
            ?? throw new NotFoundException("Interview confirmation link was not found.");
        var application = await dbContext.Applications
            .AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => candidate.Id == schedule.ApplicationId,
                cancellationToken)
            ?? throw new NotFoundException("Interview application was not found.");

        var now = timeProvider.GetUtcNow();
        if (schedule.TokenStatus == JobHub.Domain.Interviews.TokenStatus.Active
            && now >= schedule.ExpiresAt)
        {
            schedule.MarkExpired(now);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return new VerifyInterviewTokenResponse(
            schedule.Id,
            schedule.ApplicationId,
            schedule.StartTime,
            schedule.DurationMins,
            schedule.Mode,
            schedule.LocationOrLink,
            schedule.ExpiresAt,
            schedule.TokenStatus,
            application.CurrentStatus,
            schedule.TokenStatus == JobHub.Domain.Interviews.TokenStatus.Active);
    }
}

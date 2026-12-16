using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Applications.Models;
using JobHub.Domain.Applications;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Applications.TransitionApplicationStatus;

public sealed class TransitionStatusCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<TransitionStatusCommand, ApplicationMutationResponse>
{
    public async Task<ApplicationMutationResponse> Handle(
        TransitionStatusCommand request,
        CancellationToken cancellationToken)
    {
        var employerId = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated employer is required.");
        var application = await dbContext.Applications
            .SingleOrDefaultAsync(
                candidate => candidate.Id == request.ApplicationId,
                cancellationToken)
            ?? throw new NotFoundException("Application was not found.");
        var job = await dbContext.Jobs
            .SingleOrDefaultAsync(candidate => candidate.Id == application.JobId, cancellationToken)
            ?? throw new NotFoundException("Application was not found.");

        if (job.EmployerId != employerId)
        {
            throw new NotFoundException("Application was not found.");
        }

        var now = timeProvider.GetUtcNow();
        application.TransitionTo(request.TargetStatus, employerId, request.Note, now);
        if (request.TargetStatus == ApplicationStatus.Hired)
        {
            job.RecordHire(now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new ApplicationMutationResponse(
            application.Id,
            application.CurrentStatus,
            application.RejectReason);
    }
}

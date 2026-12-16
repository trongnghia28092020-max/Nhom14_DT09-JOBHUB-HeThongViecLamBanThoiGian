using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Jobs.Models;
using JobHub.Domain.Jobs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Jobs.ReviewJob;

public sealed class ReviewJobCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<ReviewJobCommand, JobMutationResponse>
{
    public async Task<JobMutationResponse> Handle(
        ReviewJobCommand request,
        CancellationToken cancellationToken)
    {
        var adminId = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated administrator is required.");
        var job = await dbContext.Jobs
            .SingleOrDefaultAsync(candidate => candidate.Id == request.JobId, cancellationToken)
            ?? throw new NotFoundException("Job posting was not found.");
        var now = timeProvider.GetUtcNow();

        if (request.Action == ReviewAction.Approve)
        {
            job.Approve(adminId, now);
        }
        else
        {
            job.Reject(adminId, request.RejectReason!, now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new JobMutationResponse(job.Id, job.Status, job.RejectReason);
    }
}

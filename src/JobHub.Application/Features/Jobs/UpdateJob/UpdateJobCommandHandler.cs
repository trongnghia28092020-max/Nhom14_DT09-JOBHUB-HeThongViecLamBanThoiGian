using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Jobs.Models;
using JobHub.Domain.Jobs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JobHub.Application.Features.Jobs.UpdateJob;

public sealed class UpdateJobCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateJobCommand, JobMutationResponse>
{
    public async Task<JobMutationResponse> Handle(
        UpdateJobCommand request,
        CancellationToken cancellationToken)
    {
        var employerId = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated employer is required.");
        var job = await dbContext.Jobs
            .SingleOrDefaultAsync(candidate => candidate.Id == request.JobId, cancellationToken)
            ?? throw new NotFoundException("Job posting was not found.");

        if (job.EmployerId != employerId)
        {
            throw new NotFoundException("Job posting was not found.");
        }

        var now = timeProvider.GetUtcNow();
        job.UpdateDetails(
            request.Title,
            request.Description,
            request.ShiftType,
            request.SalaryMin,
            request.SalaryMax,
            request.WorkLocation,
            request.Headcount,
            request.ExpireDate,
            now);

        if (request.SubmitForReview && job.Status is JobStatus.Draft or JobStatus.Rejected)
        {
            job.SubmitForReview(now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new JobMutationResponse(job.Id, job.Status, job.RejectReason);
    }
}

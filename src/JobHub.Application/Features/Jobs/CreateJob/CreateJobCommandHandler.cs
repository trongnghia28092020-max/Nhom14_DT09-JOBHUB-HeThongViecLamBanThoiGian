using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Jobs.Models;
using JobHub.Domain.Jobs;
using MediatR;

namespace JobHub.Application.Features.Jobs.CreateJob;

public sealed class CreateJobCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<CreateJobCommand, JobMutationResponse>
{
    public async Task<JobMutationResponse> Handle(
        CreateJobCommand request,
        CancellationToken cancellationToken)
    {
        var employerId = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated employer is required.");
        var now = timeProvider.GetUtcNow();
        var job = new JobPosting(
            employerId,
            request.Title,
            request.Description,
            request.ShiftType,
            request.SalaryMin,
            request.SalaryMax,
            request.WorkLocation,
            request.Headcount,
            request.ExpireDate,
            now);

        if (request.SubmitForReview)
        {
            job.SubmitForReview(now);
        }

        dbContext.Jobs.Add(job);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new JobMutationResponse(job.Id, job.Status, job.RejectReason);
    }
}

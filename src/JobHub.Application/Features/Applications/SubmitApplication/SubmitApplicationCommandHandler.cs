using JobHub.Application.Common.Exceptions;
using JobHub.Application.Common.Interfaces;
using JobHub.Application.Features.Applications.Models;
using JobHub.Domain.Applications;
using MediatR;
using Microsoft.EntityFrameworkCore;
using JobApplication = JobHub.Domain.Applications.Application;

namespace JobHub.Application.Features.Applications.SubmitApplication;

public sealed class SubmitApplicationCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<SubmitApplicationCommand, ApplicationMutationResponse>
{
    public async Task<ApplicationMutationResponse> Handle(
        SubmitApplicationCommand request,
        CancellationToken cancellationToken)
    {
        var studentId = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated student is required.");
        var job = await dbContext.Jobs
            .SingleOrDefaultAsync(candidate => candidate.Id == request.JobId, cancellationToken)
            ?? throw new NotFoundException("Job posting was not found.");
        var previousApplications = await dbContext.Applications
            .AsNoTracking()
            .Where(application => application.JobId == job.Id && application.StudentId == studentId)
            .ToListAsync(cancellationToken);

        var application = JobApplication.Submit(
            job,
            studentId,
            request.CvUrl,
            request.AvailableShifts,
            request.IntroductionMessage,
            previousApplications,
            timeProvider.GetUtcNow());

        dbContext.Applications.Add(application);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new ApplicationMutationResponse(
            application.Id,
            application.CurrentStatus,
            application.RejectReason);
    }
}

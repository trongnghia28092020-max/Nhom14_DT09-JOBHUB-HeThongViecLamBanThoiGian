using JobHub.Domain.Applications;
using JobHub.Domain.Interviews;
using JobHub.Domain.Jobs;
using Microsoft.EntityFrameworkCore;
using JobApplication = JobHub.Domain.Applications.Application;

namespace JobHub.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<JobPosting> Jobs { get; }

    DbSet<JobApplication> Applications { get; }

    DbSet<ApplicationStatusLog> ApplicationStatusLogs { get; }

    DbSet<InterviewSchedule> InterviewSchedules { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

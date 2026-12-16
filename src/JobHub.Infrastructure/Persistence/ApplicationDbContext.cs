using JobHub.Application.Common.Interfaces;
using JobHub.Domain.Applications;
using JobHub.Domain.Interviews;
using JobHub.Domain.Jobs;
using JobHub.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using JobApplication = JobHub.Domain.Applications.Application;

namespace JobHub.Infrastructure.Persistence;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options), IApplicationDbContext
{
    public DbSet<JobPosting> Jobs => Set<JobPosting>();

    public DbSet<JobApplication> Applications => Set<JobApplication>();

    public DbSet<ApplicationStatusLog> ApplicationStatusLogs => Set<ApplicationStatusLog>();

    public DbSet<InterviewSchedule> InterviewSchedules => Set<InterviewSchedule>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        builder.Entity<ApplicationUser>().ToTable("asp_net_users");
        builder.Entity<ApplicationRole>().ToTable("asp_net_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("asp_net_user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("asp_net_user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("asp_net_user_tokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("asp_net_role_claims");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("asp_net_user_roles");
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FullName).HasMaxLength(200).IsRequired();
            entity.Property(user => user.CompanyName).HasMaxLength(200);
            entity.Property(user => user.TaxCode).HasMaxLength(50);
            entity.HasIndex(user => user.NormalizedEmail).IsUnique();
        });
    }
}

using JobHub.Domain.Jobs;
using JobHub.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobHub.Infrastructure.Persistence.Configurations;

internal sealed class JobPostingConfiguration : IEntityTypeConfiguration<JobPosting>
{
    public void Configure(EntityTypeBuilder<JobPosting> builder)
    {
        builder.ToTable("job_postings", table =>
        {
            table.HasCheckConstraint("ck_job_postings_salary_range", "salary_min >= 0 AND salary_max >= salary_min");
            table.HasCheckConstraint("ck_job_postings_headcount", "headcount >= 1 AND hired_count >= 0 AND hired_count <= headcount");
            table.HasCheckConstraint(
                "ck_job_postings_reject_reason",
                "status <> 'REJECTED' OR char_length(trim(reject_reason)) >= 15");
        });

        builder.HasKey(job => job.Id);
        builder.Property(job => job.Id).ValueGeneratedNever();
        builder.Ignore(job => job.DomainEvents);
        builder.Property(job => job.CreatedAt).IsRequired();
        builder.Property(job => job.UpdatedAt).IsRequired();
        builder.Property(job => job.Title).HasMaxLength(200).IsRequired();
        builder.Property(job => job.Description).HasColumnType("text").IsRequired();
        builder.Property(job => job.ShiftType).HasMaxLength(100).IsRequired();
        builder.Property(job => job.SalaryMin).HasPrecision(12, 2);
        builder.Property(job => job.SalaryMax).HasPrecision(12, 2);
        builder.Property(job => job.WorkLocation).HasMaxLength(250).IsRequired();
        builder.Property(job => job.Status).HasMaxLength(20).HasUppercaseStringConversion();
        builder.Property(job => job.RejectReason).HasColumnType("text");
        builder.Property(job => job.ExpireDate).IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(job => job.EmployerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(job => job.ApprovedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(job => new { job.Status, job.CreatedAt });
        builder.HasIndex(job => job.EmployerId);
        builder.HasIndex(job => job.ExpireDate)
            .HasDatabaseName("ix_jobs_public")
            .HasFilter("status = 'APPROVED'");
        builder.ConfigureConcurrencyToken();
    }
}

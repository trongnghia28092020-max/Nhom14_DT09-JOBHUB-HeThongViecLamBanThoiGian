using System.Text.Json;
using JobHub.Domain.Applications;
using JobHub.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using JobApplication = JobHub.Domain.Applications.Application;

namespace JobHub.Infrastructure.Persistence.Configurations;

internal sealed class ApplicationConfiguration : IEntityTypeConfiguration<JobApplication>
{
    private static readonly ValueConverter<IReadOnlyCollection<string>, string> ShiftsConverter = new(
        shifts => JsonSerializer.Serialize(shifts, (JsonSerializerOptions?)null),
        json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>());

    private static readonly ValueComparer<IReadOnlyCollection<string>> ShiftsComparer = new(
        (left, right) => left!.SequenceEqual(right!),
        shifts => shifts.Aggregate(0, (hash, shift) => HashCode.Combine(hash, shift.GetHashCode())),
        shifts => (IReadOnlyCollection<string>)shifts.ToArray());

    public void Configure(EntityTypeBuilder<JobApplication> builder)
    {
        builder.ToTable("applications", table =>
            table.HasCheckConstraint("ck_applications_reject_reason", "status <> 'REJECTED' OR reject_reason IS NOT NULL"));

        builder.HasKey(application => application.Id);
        builder.Property(application => application.Id).ValueGeneratedNever();
        builder.Ignore(application => application.DomainEvents);
        builder.Property(application => application.CreatedAt).IsRequired();
        builder.Property(application => application.UpdatedAt).IsRequired();
        builder.Property(application => application.CvUrl).HasMaxLength(2048).IsRequired();
        builder.Property(application => application.AvailableShifts)
            .HasConversion(ShiftsConverter)
            .HasColumnType("jsonb")
            .Metadata.SetValueComparer(ShiftsComparer);
        builder.Property(application => application.IntroductionMessage).HasMaxLength(2000);
        builder.Property(application => application.CurrentStatus)
            .HasColumnName("status")
            .HasMaxLength(30)
            .HasUppercaseStringConversion();
        builder.Property(application => application.RejectReason).HasColumnType("text");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(application => application.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<JobHub.Domain.Jobs.JobPosting>()
            .WithMany()
            .HasForeignKey(application => application.JobId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(application => application.Logs)
            .WithOne()
            .HasForeignKey(log => log.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(application => application.Logs).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(application => new { application.JobId, application.StudentId })
            .IsUnique()
            .HasDatabaseName("uq_application_job_student");
        builder.HasIndex(application => new { application.StudentId, application.CurrentStatus });
        builder.HasIndex(application => new { application.JobId, application.CurrentStatus });
        builder.ConfigureConcurrencyToken();
    }
}

using System.Text.Json;
using JobHub.Domain.Interviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace JobHub.Infrastructure.Persistence.Configurations;

internal sealed class InterviewScheduleConfiguration : IEntityTypeConfiguration<InterviewSchedule>
{
    private static readonly ValueConverter<IReadOnlyCollection<DateTimeOffset>, string> SlotsConverter = new(
        slots => JsonSerializer.Serialize(slots, (JsonSerializerOptions?)null),
        json => JsonSerializer.Deserialize<List<DateTimeOffset>>(json, (JsonSerializerOptions?)null) ?? new List<DateTimeOffset>());

    private static readonly ValueComparer<IReadOnlyCollection<DateTimeOffset>> SlotsComparer = new(
        (left, right) => left!.SequenceEqual(right!),
        slots => slots.Aggregate(0, (hash, slot) => HashCode.Combine(hash, slot.GetHashCode())),
        slots => (IReadOnlyCollection<DateTimeOffset>)slots.ToArray());

    public void Configure(EntityTypeBuilder<InterviewSchedule> builder)
    {
        builder.ToTable("interview_schedules", table =>
        {
            table.HasCheckConstraint("ck_interview_schedules_reschedule_count", "reschedule_count BETWEEN 0 AND 1");
            table.HasCheckConstraint(
                "ck_interview_schedules_duration",
                "duration_mins IN (15, 30, 45, 60)");
        });

        builder.HasKey(schedule => schedule.Id);
        builder.Property(schedule => schedule.Id).ValueGeneratedNever();
        builder.Ignore(schedule => schedule.DomainEvents);
        builder.Property(schedule => schedule.CreatedAt).IsRequired();
        builder.Property(schedule => schedule.UpdatedAt).IsRequired();
        builder.Property(schedule => schedule.Mode).HasMaxLength(10).HasUppercaseStringConversion();
        builder.Property(schedule => schedule.LocationOrLink).HasMaxLength(500).IsRequired();
        builder.Property(schedule => schedule.InterviewerContact).HasMaxLength(255);
        builder.Property(schedule => schedule.ConfirmTokenHash).HasMaxLength(64).IsRequired();
        builder.Property(schedule => schedule.TokenStatus)
            .HasColumnName("token_status")
            .HasMaxLength(30)
            .HasUppercaseStringConversion();
        builder.Property(schedule => schedule.ProposedSlots)
            .HasConversion(SlotsConverter)
            .HasColumnType("jsonb")
            .Metadata.SetValueComparer(SlotsComparer);

        builder.HasOne<JobHub.Domain.Applications.Application>()
            .WithMany()
            .HasForeignKey(schedule => schedule.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(schedule => schedule.ConfirmTokenHash)
            .IsUnique()
            .HasDatabaseName("ux_interview_schedules_confirm_token_hash");
        builder.HasIndex(schedule => new { schedule.ApplicationId, schedule.CreatedAt });
        builder.HasIndex(schedule => new { schedule.TokenStatus, schedule.ExpiresAt });
        builder.ConfigureConcurrencyToken();
    }
}

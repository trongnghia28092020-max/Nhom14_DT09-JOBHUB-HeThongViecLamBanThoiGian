using JobHub.Domain.Applications;
using JobHub.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobHub.Infrastructure.Persistence.Configurations;

internal sealed class ApplicationStatusLogConfiguration : IEntityTypeConfiguration<ApplicationStatusLog>
{
    public void Configure(EntityTypeBuilder<ApplicationStatusLog> builder)
    {
        builder.ToTable("application_status_logs");
        builder.HasKey(log => log.Id);
        builder.Property(log => log.Id)
            .ValueGeneratedNever()
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Ignore(log => log.DomainEvents);
        builder.Ignore(log => log.RowVersion);
        builder.Property(log => log.CreatedAt)
            .IsRequired()
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Ignore(log => log.UpdatedAt);
        builder.Property(log => log.FromStatus)
            .HasMaxLength(30)
            .HasUppercaseStringConversion()
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Property(log => log.ToStatus)
            .HasMaxLength(30)
            .HasUppercaseStringConversion()
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Property(log => log.Note)
            .HasColumnType("text")
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Property(log => log.ApplicationId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        builder.Property(log => log.ChangedBy).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(log => log.ChangedBy)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(log => new { log.ApplicationId, log.CreatedAt });
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobHub.Infrastructure.Persistence.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages", table =>
        {
            table.HasCheckConstraint("ck_outbox_messages_attempt_count", "attempt_count >= 0");
            table.HasCheckConstraint(
                "ck_outbox_messages_sent_lease",
                "sent_at IS NULL OR lease_expires_at IS NULL");
        });

        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).ValueGeneratedNever();
        builder.Property(message => message.ProtectedPayload).HasColumnType("text").IsRequired();
        builder.Property(message => message.CreatedAt).IsRequired();
        builder.Property(message => message.NextAttemptAt).IsRequired();
        builder.Property(message => message.AttemptCount).IsRequired();
        builder.Property(message => message.LastErrorCode).HasMaxLength(200);
        builder.HasIndex(message => new { message.SentAt, message.NextAttemptAt, message.LeaseExpiresAt })
            .HasDatabaseName("ix_outbox_messages_pending");
        builder.ConfigureConcurrencyToken();
    }
}

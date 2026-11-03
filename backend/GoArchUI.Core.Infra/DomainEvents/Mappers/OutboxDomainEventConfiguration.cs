using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Infra.DomainEvents.Entity;

namespace GoArchUI.Core.Infra.DomainEvents.Mappers;

public class OutboxDomainEventConfiguration : IEntityTypeConfiguration<OutboxDomainEvent>
{
    public const string TableName = "domain_events_outbox";

    public void Configure(EntityTypeBuilder<OutboxDomainEvent> builder)
    {
        builder.ToTable(TableName);

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(e => e.EventType)
            .HasColumnName("event_type")
            .HasMaxLength(OutboxDomainEvent.EventTypeMaxLength)
            .IsRequired();

        builder.Property(e => e.AggregateId)
            .HasColumnName("aggregate_id")
            .IsRequired();

        builder.Property(e => e.Payload)
            .HasColumnName("payload")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(e => e.OccurredAt)
            .HasColumnName("occurred_at")
            .IsRequired();

        builder.Property(e => e.ProcessedAt)
            .HasColumnName("processed_at");

        builder.Property(e => e.Attempts)
            .HasColumnName("attempts")
            .HasDefaultValue(0)
            .ValueGeneratedNever();

        builder.Property(e => e.LastError)
            .HasColumnName("last_error")
            .HasMaxLength(OutboxDomainEvent.LastErrorMaxLength);

        // Partial index: only what a consumer will poll for, so it stays small as processed events pile up.
        builder.HasIndex(e => e.OccurredAt)
            .HasDatabaseName("IX_domain_events_outbox_pending")
            .HasFilter("processed_at IS NULL");
    }
}

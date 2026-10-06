using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Infra.Emails.Entity;

namespace GoArchUI.Core.Infra.Emails.Mappers;

public class OutboxEmailConfiguration : IEntityTypeConfiguration<OutboxEmail>
{
    public const string TableName = "email_outbox";

    public void Configure(EntityTypeBuilder<OutboxEmail> builder)
    {
        builder.ToTable(TableName);

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(e => e.ToAddress)
            .HasColumnName("to_address")
            .HasMaxLength(OutboxEmail.AddressMaxLength)
            .IsRequired();

        builder.Property(e => e.ToName)
            .HasColumnName("to_name")
            .HasMaxLength(OutboxEmail.NameMaxLength);

        builder.Property(e => e.Subject)
            .HasColumnName("subject")
            .HasMaxLength(OutboxEmail.SubjectMaxLength)
            .IsRequired();

        builder.Property(e => e.HtmlBody)
            .HasColumnName("html_body");

        builder.Property(e => e.TextBody)
            .HasColumnName("text_body");

        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(e => e.NextAttemptAt)
            .HasColumnName("next_attempt_at")
            .IsRequired();

        builder.Property(e => e.Attempts)
            .HasColumnName("attempts")
            .HasDefaultValue(0)
            .ValueGeneratedNever();

        builder.Property(e => e.LastError)
            .HasColumnName("last_error")
            .HasMaxLength(OutboxEmail.LastErrorMaxLength);

        builder.Property(e => e.SentAt)
            .HasColumnName("sent_at");

        builder.Property(e => e.FailedAt)
            .HasColumnName("failed_at");

        // Partial index: covers only what the dispatcher polls for, so it stays small as sent mail piles up.
        builder.HasIndex(e => e.NextAttemptAt)
            .HasDatabaseName("IX_email_outbox_pending")
            .HasFilter("sent_at IS NULL AND failed_at IS NULL");
    }
}

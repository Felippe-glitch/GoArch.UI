using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.TrustedDevices.Entity;

namespace GoArchUI.Core.Infra.TrustedDevices.Mappers;

public class TrustedDeviceConfiguration : IEntityTypeConfiguration<TrustedDevice>
{
    public void Configure(EntityTypeBuilder<TrustedDevice> builder)
    {
        builder.ToTable("trusted_devices");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(d => d.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(d => d.TokenHash)
            .HasColumnName("token_hash")
            .HasMaxLength(TrustedDevice.TokenHashMaxLength)
            .IsRequired();

        builder.Property(d => d.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(d => d.ExpiresAt)
            .HasColumnName("expires_at")
            .IsRequired();

        builder.Property(d => d.LastUsedAt)
            .HasColumnName("last_used_at");

        builder.Property(d => d.FailedLoginCount)
            .HasColumnName("failed_login_count")
            .HasDefaultValue(0)
            .ValueGeneratedNever();

        builder.Property(d => d.LastFailedLoginAt)
            .HasColumnName("last_failed_login_at");

        builder.Property(d => d.LockoutEnd)
            .HasColumnName("lockout_end");

        builder.HasIndex(d => d.TokenHash).IsUnique();
        // The cleanup job deletes by expiration.
        builder.HasIndex(d => d.ExpiresAt);
    }
}

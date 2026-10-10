using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.UserSessions.Entity;

namespace GoArchUI.Core.Infra.UserSessions.Mappers;

public class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(s => s.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(s => s.RefreshTokenHash)
            .HasColumnName("refresh_token_hash")
            .HasMaxLength(UserSession.RefreshTokenHashMaxLength)
            .IsRequired();

        builder.Property(s => s.IpAddress)
            .HasColumnName("ip_address")
            .HasColumnType("inet");

        builder.Property(s => s.UserAgent)
            .HasColumnName("user_agent");

        builder.Property(s => s.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(s => s.ExpiresAt)
            .HasColumnName("expires_at")
            .IsRequired();

        builder.Property(s => s.RevokedAt)
            .HasColumnName("revoked_at");

        // Concurrency token on PostgreSQL's system column xmin (changes on every UPDATE), as a shadow
        // property so the domain doesn't carry it. Two refreshes presenting the same token both read
        // the session as active; without this, both would revoke it and get a valid new session,
        // and the reuse detection would never fire. With it, the second save is refused.
        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();

        builder.HasIndex(s => s.RefreshTokenHash).IsUnique();

        builder.Ignore(s => s.IsRevoked);
    }
}

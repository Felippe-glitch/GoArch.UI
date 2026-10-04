using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.UserIdentities.Entity;
using GoArchUI.Core.Domain.UserIdentities.Enums;
using GoArchUI.Core.Infra.Common.Converters;

namespace GoArchUI.Core.Infra.UserIdentities.Mappers;

public class UserIdentityConfiguration : IEntityTypeConfiguration<UserIdentity>
{
    public void Configure(EntityTypeBuilder<UserIdentity> builder)
    {
        builder.ToTable("user_identities");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(i => i.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(i => i.Provider)
            .HasColumnName("provider")
            .HasConversion<UpperCaseEnumConverter<AuthProviderEnum>>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(i => i.ProviderUserId)
            .HasColumnName("provider_user_id")
            .HasMaxLength(UserIdentity.ProviderUserIdMaxLength)
            .IsRequired();

        builder.Property(i => i.ProviderEmail)
            .HasColumnName("provider_email")
            .HasMaxLength(UserIdentity.ProviderEmailMaxLength);

        builder.Property(i => i.ProviderUsername)
            .HasColumnName("provider_username")
            .HasMaxLength(UserIdentity.ProviderUsernameMaxLength);

        builder.Property(i => i.ProviderAvatarUrl)
            .HasColumnName("provider_avatar_url");

        builder.Property(i => i.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(i => i.LastLoginAt)
            .HasColumnName("last_login_at");

        builder.HasIndex(i => new { i.Provider, i.ProviderUserId }).IsUnique();
    }
}

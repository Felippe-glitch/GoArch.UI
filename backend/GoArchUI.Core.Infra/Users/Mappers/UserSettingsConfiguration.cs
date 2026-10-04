using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Infra.Common.Converters;

namespace GoArchUI.Core.Infra.Users.Mappers;

public class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.ToTable("user_settings");

        builder.HasKey(s => s.UserId);

        builder.Property(s => s.UserId)
            .HasColumnName("user_id")
            .ValueGeneratedNever();

        builder.Property(s => s.Theme)
            .HasColumnName("theme")
            .HasConversion<UpperCaseEnumConverter<ThemeEnum>>()
            .HasMaxLength(20)
            .HasDefaultValue(ThemeEnum.System)
            .ValueGeneratedNever();

        builder.Property(s => s.Language)
            .HasColumnName("language")
            .HasMaxLength(UserSettings.LanguageMaxLength)
            .HasDefaultValue(UserSettings.DefaultLanguage)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(s => s.EmailNotifications)
            .HasColumnName("email_notifications")
            .HasDefaultValue(true)
            .ValueGeneratedNever();

        builder.Property(s => s.PublicProfile)
            .HasColumnName("public_profile")
            .HasDefaultValue(true)
            .ValueGeneratedNever();

        builder.Property(s => s.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(s => s.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();
    }
}

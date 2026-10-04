using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.UserSettings.Entity;
using GoArchUI.Core.Domain.UserSettings.Enums;
using GoArchUI.Core.Infra.Common.Converters;

namespace GoArchUI.Core.Infra.UserSettings.Mappers;

public class UserSettingConfiguration : IEntityTypeConfiguration<UserSetting>
{
    public void Configure(EntityTypeBuilder<UserSetting> builder)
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
            .HasMaxLength(UserSetting.LanguageMaxLength)
            .HasDefaultValue(UserSetting.DefaultLanguage)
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

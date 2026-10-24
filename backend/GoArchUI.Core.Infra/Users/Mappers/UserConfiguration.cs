using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.UserSettings.Entity;
using GoArchUI.Core.Infra.Common.Converters;

namespace GoArchUI.Core.Infra.Users.Mappers;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(u => u.Username)
            .HasColumnName("username")
            .HasMaxLength(User.UsernameMaxLength)
            .IsRequired();

        builder.Property(u => u.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(User.DisplayNameMaxLength)
            .IsRequired();

        builder.Property(u => u.Email)
            .HasColumnName("email")
            .HasMaxLength(User.EmailMaxLength)
            .IsRequired();

        builder.Property(u => u.PasswordHash)
            .HasColumnName("password_hash")
            .HasMaxLength(User.PasswordHashMaxLength);

        builder.Property(u => u.EmailVerified)
            .HasColumnName("email_verified")
            .HasDefaultValue(false)
            .ValueGeneratedNever();

        builder.Property(u => u.AvatarUrl)
            .HasColumnName("avatar_url");

        builder.Property(u => u.Bio)
            .HasColumnName("bio");

        builder.Property(u => u.WebsiteUrl)
            .HasColumnName("website_url");

        builder.Property(u => u.GithubUrl)
            .HasColumnName("github_url");

        builder.Property(u => u.LinkedinUrl)
            .HasColumnName("linkedin_url");

        builder.Property(u => u.Status)
            .HasColumnName("status")
            .HasConversion<UpperCaseEnumConverter<UserStatusEnum>>()
            .HasMaxLength(20)
            .HasDefaultValue(UserStatusEnum.Active)
            .ValueGeneratedNever();

        builder.Property(u => u.Role)
            .HasColumnName("role")
            .HasConversion<UpperCaseEnumConverter<UserRoleEnum>>()
            .HasMaxLength(30)
            .HasDefaultValue(UserRoleEnum.User)
            .ValueGeneratedNever();

        builder.Property(u => u.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(u => u.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.Property(u => u.LastLoginAt)
            .HasColumnName("last_login_at");

        builder.Property(u => u.FailedLoginCount)
            .HasColumnName("failed_login_count")
            .HasDefaultValue(0)
            .ValueGeneratedNever();

        builder.Property(u => u.LastFailedLoginAt)
            .HasColumnName("last_failed_login_at");

        builder.Property(u => u.LockoutEnd)
            .HasColumnName("lockout_end");

        builder.Property(u => u.TrustedDevicesValidAfter)
            .HasColumnName("trusted_devices_valid_after");

        builder.Property(u => u.DeletedAt)
            .HasColumnName("deleted_at");

        builder.Ignore(u => u.IsActive);

        builder.HasIndex(u => u.Username).IsUnique();
        builder.HasIndex(u => u.Email).IsUnique();

        builder.HasOne(u => u.Settings)
            .WithOne()
            .HasForeignKey<UserSetting>(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.Identities)
            .WithOne()
            .HasForeignKey(i => i.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.Sessions)
            .WithOne()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.EmailVerificationTokens)
            .WithOne()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.PasswordResetTokens)
            .WithOne()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(u => u.TrustedDevices)
            .WithOne()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // 1:1 and tiny: always loaded with the user, so responses never come back with null settings.
        builder.Navigation(u => u.Settings).AutoInclude();

        builder.Navigation(u => u.Identities).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(u => u.Sessions).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(u => u.EmailVerificationTokens).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(u => u.PasswordResetTokens).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(u => u.TrustedDevices).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

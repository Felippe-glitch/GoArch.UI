using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using GoArchUI.Core.Domain.ComponentFiles.Entity;
using GoArchUI.Core.Domain.ComponentPreviews.Entity;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.ComponentTags.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.EmailVerificationTokens.Entity;
using GoArchUI.Core.Domain.PasswordResetTokens.Entity;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.Tags.Entity;
using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.TrustedDevices.Entity;
using GoArchUI.Core.Domain.UserIdentities.Entity;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.UserSessions.Entity;
using GoArchUI.Core.Domain.UserSettings.Entity;
using GoArchUI.Core.Infra.Common.Converters;
using GoArchUI.Core.Infra.DomainEvents.Entity;
using GoArchUI.Core.Infra.Emails.Entity;
using GoArchUI.Core.Infra.Settings;

namespace GoArchUI.Core.Infra;

public class GoArchUIDbContext(DbContextOptions<GoArchUIDbContext> options, PostgreSqlSettings? settings = null) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserIdentity> UserIdentities => Set<UserIdentity>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<EmailVerificationToken> EmailVerificationTokens => Set<EmailVerificationToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<UserSetting> UserSettings => Set<UserSetting>();
    public DbSet<TrustedDevice> TrustedDevices => Set<TrustedDevice>();
    public DbSet<OutboxEmail> EmailOutbox => Set<OutboxEmail>();
    public DbSet<OutboxDomainEvent> DomainEventsOutbox => Set<OutboxDomainEvent>();
    public DbSet<Component> Components => Set<Component>();
    public DbSet<ComponentVariant> ComponentVariants => Set<ComponentVariant>();
    public DbSet<ComponentFile> ComponentFiles => Set<ComponentFile>();
    public DbSet<ComponentPreview> ComponentPreviews => Set<ComponentPreview>();
    public DbSet<ComponentTag> ComponentTags => Set<ComponentTag>();
    public DbSet<Technology> Technologies => Set<Technology>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<StorageObject> StorageObjects => Set<StorageObject>();
    /// <summary>ASP.NET Data Protection key ring, shared by every API instance (see DataProtectionKeyConfiguration).</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>()
            .HaveConversion<UtcDateTimeConverter>()
            .HaveColumnType(UtcDateTimeConverter.ColumnType);

        configurationBuilder.Properties<DateTime?>()
            .HaveConversion<UtcDateTimeConverter>()
            .HaveColumnType(UtcDateTimeConverter.ColumnType);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        if (!string.IsNullOrWhiteSpace(settings?.Schema))
            modelBuilder.HasDefaultSchema(settings.Schema);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GoArchUIDbContext).Assembly);
    }
}

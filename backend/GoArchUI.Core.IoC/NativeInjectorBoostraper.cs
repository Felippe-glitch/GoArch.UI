using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using GoArchUI.Core.App.Auth.Service;
using GoArchUI.Core.App.Auth.Service.Interface;
using GoArchUI.Core.App.Auth.Settings;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.Common.Email;
using GoArchUI.Core.App.Common.Settings;
using GoArchUI.Core.App.Common.Storage;
using GoArchUI.Core.App.ComponentFiles.Service;
using GoArchUI.Core.App.ComponentFiles.Service.Interface;
using GoArchUI.Core.App.ComponentPreviews.Service;
using GoArchUI.Core.App.ComponentPreviews.Service.Interface;
using GoArchUI.Core.App.ComponentPreviews.Settings;
using GoArchUI.Core.App.Components.Service;
using GoArchUI.Core.App.Components.Service.Interface;
using GoArchUI.Core.App.ComponentVariants.Service;
using GoArchUI.Core.App.ComponentVariants.Service.Interface;
using GoArchUI.Core.App.StorageObjects.Service;
using GoArchUI.Core.App.StorageObjects.Service.Interface;
using GoArchUI.Core.App.Tags.Service;
using GoArchUI.Core.App.Tags.Service.Interface;
using GoArchUI.Core.App.Technologies.Service;
using GoArchUI.Core.App.Technologies.Service.Interface;
using GoArchUI.Core.App.Users.Service;
using GoArchUI.Core.App.Users.Service.Interface;
using GoArchUI.Core.App.UserSettings.Service;
using GoArchUI.Core.App.UserSettings.Service.Interface;
using GoArchUI.Core.CrossCutting.Security;
using GoArchUI.Core.Domain.Common.Events;
using GoArchUI.Core.Domain.ComponentFiles.Interfaces.Service;
using GoArchUI.Core.Domain.ComponentFiles.Service;
using GoArchUI.Core.Domain.ComponentPreviews.Interfaces.Service;
using GoArchUI.Core.Domain.ComponentPreviews.Service;
using GoArchUI.Core.Domain.Components.Interfaces.Service;
using GoArchUI.Core.Domain.Components.Repository;
using GoArchUI.Core.Domain.Components.Service;
using GoArchUI.Core.Domain.ComponentVariants.Interfaces.Service;
using GoArchUI.Core.Domain.ComponentVariants.Service;
using GoArchUI.Core.Domain.StorageObjects.Interfaces.Service;
using GoArchUI.Core.Domain.StorageObjects.Repository;
using GoArchUI.Core.Domain.StorageObjects.Service;
using GoArchUI.Core.Domain.Tags.Interfaces.Service;
using GoArchUI.Core.Domain.Tags.Repository;
using GoArchUI.Core.Domain.Tags.Service;
using GoArchUI.Core.Domain.Technologies.Interfaces.Service;
using GoArchUI.Core.Domain.Technologies.Repository;
using GoArchUI.Core.Domain.Technologies.Service;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
using GoArchUI.Core.Domain.Users.Repository;
using GoArchUI.Core.Domain.Users.Service;
using GoArchUI.Core.Domain.UserSettings.Interfaces.Service;
using GoArchUI.Core.Domain.UserSettings.Service;
using GoArchUI.Core.Infra;
using GoArchUI.Core.Infra.Common;
using GoArchUI.Core.Infra.Components.Repository;
using GoArchUI.Core.Infra.DomainEvents;
using GoArchUI.Core.Infra.Emails;
using GoArchUI.Core.Infra.Settings;
using GoArchUI.Core.Infra.Storage;
using GoArchUI.Core.Infra.StorageObjects.Repository;
using GoArchUI.Core.Infra.Tags.Repository;
using GoArchUI.Core.Infra.Technologies.Repository;
using GoArchUI.Core.Infra.Users.Repository;
using GoArchUI.Core.IoC.Config;
using GoArchUI.Core.IoC.Config.Auth;
using GoArchUI.Core.IoC.Config.Cache;
using GoArchUI.Core.IoC.Config.Database;
using GoArchUI.Core.Jobs.Auth;
using GoArchUI.Core.Jobs.Emails;
using GoArchUI.Core.Jobs.StorageObjects;

namespace GoArchUI.Core.IoC;

public static class NativeInjectorBoostraper
{
    public static IServiceCollection AddCommonServices(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        return services
                .AddCustomMapster()
                .AddCustomCors(configuration)
                .AddInfra(configuration, environment)
                .AddRedis(configuration)
                .AddApplication(configuration)
                .AddJwtAuth(configuration)
                .AddDomain()
                .AddJobs(configuration);
    }

    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IUserSettingService, UserSettingService>();
        services.AddScoped<IComponentService, ComponentService>();
        services.AddScoped<IComponentVariantService, ComponentVariantService>();
        services.AddScoped<IComponentFileService, ComponentFileService>();
        services.AddScoped<IComponentPreviewService, ComponentPreviewService>();
        services.AddScoped<ITechnologyService, TechnologyService>();
        services.AddScoped<ITagService, TagService>();
        services.AddScoped<IStorageObjectService, StorageObjectService>();

        return services;
    }

    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IAccessTokenService, JwtAccessTokenService>();
        services.AddScoped<IUserAppService, UserAppService>();
        services.AddScoped<IUserSettingAppService, UserSettingAppService>();
        services.AddScoped<IAuthAppService, AuthAppService>();
        services.AddScoped<IComponentAccess, ComponentAccess>();
        services.AddScoped<IComponentAppService, ComponentAppService>();
        services.AddScoped<IComponentVariantAppService, ComponentVariantAppService>();
        services.AddScoped<IComponentFileAppService, ComponentFileAppService>();
        services.AddScoped<IComponentPreviewAppService, ComponentPreviewAppService>();
        services.AddScoped<ITechnologyAppService, TechnologyAppService>();
        services.AddScoped<ITagAppService, TagAppService>();
        services.AddScoped<IStorageObjectAppService, StorageObjectAppService>();
        services.AddScoped<IMediaLinkFactory, MediaLinkFactory>();
        services.Configure<LockoutSettings>(configuration.GetSection("RateLimit:Auth"));
        services.Configure<EmbedSettings>(configuration.GetSection("Catalog:Embed"));

        // Fails at startup rather than when the first e-mail with a broken link goes out.
        services.AddOptions<FrontendSettings>()
            .Bind(configuration.GetSection("Frontend"))
            .Validate(settings => settings.IsValid, "Frontend:BaseUrl must be an absolute http(s) URL: e-mail links are built from it.")
            .ValidateOnStart();

        services.AddOptions<StorageSettings>()
            .Bind(configuration.GetSection("Storage"))
            .Validate(settings => settings.IsValid, "Storage:PublicBaseUrl must be an absolute http(s) URL (media URLs are built from it) and Storage:UploadUrlMinutes between 1 and 60.")
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddInfra(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddPostgreSqlContext(configuration, environment);
        services.AddCassandra(configuration);

        // The default key ring lives in the container's file system: lost on every deploy and not
        // shared between instances, so an OAuth login started on one instance (or before a deploy)
        // could not be finished on another. The application name keeps every instance on one ring.
        IDataProtectionBuilder dataProtection = services.AddDataProtection()
            .SetApplicationName("GoArchUI")
            .PersistKeysToDbContext<GoArchUIDbContext>();
        ProtectKeysAtRest(dataProtection, configuration, environment);
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IComponentRepository, ComponentRepository>();
        services.AddScoped<ITechnologyRepository, TechnologyRepository>();
        services.AddScoped<ITagRepository, TagRepository>();
        services.AddScoped<IStorageObjectRepository, StorageObjectRepository>();
        // Same transaction as the use case: the outbox only adds rows to the request's DbContext.
        services.AddScoped<IDomainEventOutbox, DomainEventOutbox>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddEmail(configuration, environment);
        services.AddObjectStorage(configuration);

        return services;
    }

    public static IServiceCollection AddObjectStorage(this IServiceCollection services, IConfiguration configuration)
    {
        R2Settings settings = new();
        configuration.GetSection("Storage:R2").Bind(settings);

        if (!settings.IsValid)
            throw new Exception(
                "Object storage not configured (section 'Storage:R2': AccessKeyId, SecretAccessKey, Bucket and " +
                "AccountId, or ServiceUrl for MinIO). Keys go in user-secrets or environment variables.");

        services.AddSingleton(settings);
        services.AddSingleton<IObjectStorage, R2ObjectStorage>();

        return services;
    }

    /// <summary>
    /// Encrypts the key ring before it reaches the database. In plain text, reading that one table would
    /// be enough to forge the "External" cookie, i.e. to sign in as anyone "through a provider" — read
    /// access to the database must not turn into account takeover. The certificate (a base64 PFX) lives
    /// in user-secrets or environment variables, never in the database it protects. Optional only in
    /// Development.
    /// </summary>
    private static void ProtectKeysAtRest(IDataProtectionBuilder dataProtection, IConfiguration configuration, IHostEnvironment environment)
    {
        string? certificate = configuration["DataProtection:Certificate"];

        if (string.IsNullOrWhiteSpace(certificate))
        {
            if (environment.IsDevelopment())
                return;

            throw new Exception(
                "Data Protection certificate not configured ('DataProtection:Certificate', a base64 PFX, plus " +
                "'DataProtection:CertificatePassword'). Generate one as described in GoArchUI.Core.IoC/README.md.");
        }

        X509Certificate2 key = X509CertificateLoader.LoadPkcs12(
            Convert.FromBase64String(certificate),
            configuration["DataProtection:CertificatePassword"],
            // Kept in memory only: containers have no persistent certificate store to write it to.
            X509KeyStorageFlags.EphemeralKeySet);

        dataProtection
            .ProtectKeysWithCertificate(key)
            // Decryption otherwise looks the certificate up in the machine's store, where it isn't.
            .UnprotectKeysWithAnyCertificate(key);
    }

    public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        EmailSettings settings = new();
        configuration.GetSection("Email").Bind(settings);
        services.AddSingleton(settings);

        // Same transaction as the use case: the queue only adds rows to the request's DbContext.
        services.AddScoped<IEmailQueue, EmailOutbox>();

        if (settings.Smtp.IsConfigured)
        {
            if (string.IsNullOrWhiteSpace(settings.FromAddress))
                throw new Exception("E-mail sender not configured (section 'Email:FromAddress').");

            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        }
        else if (environment.IsDevelopment())
        {
            // No mail server in local development: e-mails (links included) go to the log.
            services.AddSingleton<IEmailSender, LogEmailSender>();
        }
        else
        {
            throw new Exception("SMTP server not configured (section 'Email:Smtp:Host').");
        }

        return services;
    }

    public static IServiceCollection AddJobs(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<StorageCleanupSettings>(configuration.GetSection("Storage:Cleanup"));
        services.AddHostedService<EmailDispatcherJob>();
        services.AddHostedService<AuthCleanupJob>();
        services.AddHostedService<StorageCleanupJob>();

        return services;
    }
}

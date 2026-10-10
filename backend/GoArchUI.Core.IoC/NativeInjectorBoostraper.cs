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
using GoArchUI.Core.App.Users.Service;
using GoArchUI.Core.App.Users.Service.Interface;
using GoArchUI.Core.App.UserSettings.Service;
using GoArchUI.Core.App.UserSettings.Service.Interface;
using GoArchUI.Core.CrossCutting.Security;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
using GoArchUI.Core.Domain.Users.Repository;
using GoArchUI.Core.Domain.Users.Service;
using GoArchUI.Core.Domain.UserSettings.Interfaces.Service;
using GoArchUI.Core.Domain.UserSettings.Service;
using GoArchUI.Core.Infra;
using GoArchUI.Core.Infra.Common;
using GoArchUI.Core.Infra.Emails;
using GoArchUI.Core.Infra.Settings;
using GoArchUI.Core.Infra.Users.Repository;
using GoArchUI.Core.IoC.Config;
using GoArchUI.Core.IoC.Config.Auth;
using GoArchUI.Core.IoC.Config.Cache;
using GoArchUI.Core.IoC.Config.Database;
using GoArchUI.Core.Jobs.Emails;

namespace GoArchUI.Core.IoC;

 /// <summary>
 /// Composition root responsible for registering the application's services, per context, into the API.
 /// </summary>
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
                .AddJobs();
    }

    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IUserSettingService, UserSettingService>();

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
        services.Configure<LockoutSettings>(configuration.GetSection("RateLimit:Auth"));

        // Fails at startup rather than when the first e-mail with a broken link goes out.
        services.AddOptions<FrontendSettings>()
            .Bind(configuration.GetSection("Frontend"))
            .Validate(settings => settings.IsValid, "Frontend:BaseUrl must be an absolute http(s) URL: e-mail links are built from it.")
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
        services.AddDataProtection()
            .SetApplicationName("GoArchUI")
            .PersistKeysToDbContext<GoArchUIDbContext>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddEmail(configuration, environment);

        return services;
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

    public static IServiceCollection AddJobs(this IServiceCollection services)
    {
        services.AddHostedService<EmailDispatcherJob>();

        return services;
    }
}

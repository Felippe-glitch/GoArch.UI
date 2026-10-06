using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using GoArchUI.Core.App.Auth.Service;
using GoArchUI.Core.App.Auth.Service.Interface;
using GoArchUI.Core.App.Auth.Settings;
using GoArchUI.Core.App.Common;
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
using GoArchUI.Core.Infra.Common;
using GoArchUI.Core.Infra.Users.Repository;
using GoArchUI.Core.IoC.Config;
using GoArchUI.Core.IoC.Config.Auth;
using GoArchUI.Core.IoC.Config.Database;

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
                .AddApplication(configuration)
                .AddJwtAuth(configuration)
                .AddDomain();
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

        return services;
    }

    public static IServiceCollection AddInfra(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddPostgreSqlContext(configuration, environment);
        services.AddCassandra(configuration);
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}

using GoArchUI.Core.App.Users.Profile;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.DependencyInjection;

namespace GoArchUI.Core.IoC.Config;

public static class MapsterConfig
{
    public static IServiceCollection AddCustomMapster(this IServiceCollection services)
    {
        TypeAdapterConfig config = TypeAdapterConfig.GlobalSettings;
        config.Scan(typeof(UserProfile).Assembly);

        services.AddSingleton(config);
        services.AddScoped<IMapper, ServiceMapper>();

        return services;
    }
}
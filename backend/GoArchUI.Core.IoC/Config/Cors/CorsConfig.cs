using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GoArchUI.Core.IoC.Config;

public static class CorsConfig
{
    public const string PolicyName = "FrontendPolicy";

    public static IServiceCollection AddCustomCors(this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = ResolverOrigens(configuration);

        services.AddCors(options =>
        {
            options.AddPolicy(PolicyName, policy =>
            {
                // Explicit origins only (Cors:AllowedOrigins); none configured means no cross-origin
                // access, which is right when the frontend is served from the API's own origin.
                // Credentials let a frontend on another origin of the same site (app.x.com ->
                // api.x.com) send the refresh cookie; that is never combined with "any origin".
                policy
                    .WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });

        return services;
    }

    private static string[] ResolverOrigens(IConfiguration configuration)
    {
        var origens = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        if (origens.Length == 0)
        {
            var csv = configuration["Cors:AllowedOriginsCsv"] ?? configuration["Cors:AllowedOrigins"];
            if (!string.IsNullOrWhiteSpace(csv))
                origens = csv.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        return origens
            .Select(origem => origem.TrimEnd('/'))
            .Where(origem => !string.IsNullOrWhiteSpace(origem))
            .Distinct()
            .ToArray();
    }
}

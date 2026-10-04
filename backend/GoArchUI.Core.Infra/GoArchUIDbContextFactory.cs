using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

using GoArchUI.Core.Infra.Settings;

namespace GoArchUI.Core.Infra;

/// <summary>
/// Builds a <see cref="GoArchUIDbContext"/> for `dotnet ef` (migrations add / database update)
/// without going through the app's DI container — the same appsettings the API reads at runtime
/// are read here too, so migrations are generated against the same connection/schema config.
/// Not used at application runtime; only picked up by the EF Core CLI tooling.
/// </summary>
public class GoArchUIDbContextFactory : IDesignTimeDbContextFactory<GoArchUIDbContext>
{
    public GoArchUIDbContext CreateDbContext(string[] args)
    {
        string environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        string apiProjectPath = FindApiProjectPath();

        IConfigurationRoot configuration = new ConfigurationBuilder()
            .SetBasePath(apiProjectPath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        PostgreSqlSettings settings = new();
        configuration.GetSection("Databases:PostgreSql").Bind(settings);

        if (string.IsNullOrWhiteSpace(settings.Host))
            throw new InvalidOperationException(
                "Databases:PostgreSql:Host could not be resolved for `dotnet ef`. Run the command " +
                "from the repository root (so GoArchUI.Core.Api/appsettings.Development.json is " +
                "found), or set the Databases__PostgreSql__* environment variables — e.g. " +
                "Databases__PostgreSql__Host=localhost.");

        DbContextOptionsBuilder<GoArchUIDbContext> optionsBuilder = new();
        optionsBuilder.UseNpgsql(settings.ConnectionString);

        return new GoArchUIDbContext(optionsBuilder.Options, settings);
    }

    private static string FindApiProjectPath()
    {
        const string apiFolderName = "GoArchUI.Core.Api";

        string[] candidates =
        [
            Path.Combine(Directory.GetCurrentDirectory(), apiFolderName),
            Path.Combine(Directory.GetCurrentDirectory(), "..", apiFolderName),
            Directory.GetCurrentDirectory(),
        ];

        return candidates.FirstOrDefault(Directory.Exists) ?? Directory.GetCurrentDirectory();
    }
}

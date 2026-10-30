using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using GoArchUI.Core.App.Common;
using GoArchUI.Core.Domain.Technologies.Command;
using GoArchUI.Core.Domain.Technologies.Enums;
using GoArchUI.Core.Domain.Technologies.Interfaces.Service;

namespace GoArchUI.Core.IoC.Config.Technologies;

/// <summary>
/// Registers the technologies the catalog knows about. Each one is only created when its slug is
/// missing, so restarting the API never duplicates them nor undoes what an administrator changed
/// (e.g. activating React later).
/// </summary>
public static class TechnologySeeder
{
    private sealed record Seed(string Slug, string Name, string PreviewConfig, string[] Extensions, bool IsActive);

    // Only Angular starts active (MVP); the others wait for the first expansion.
    private static readonly Seed[] Technologies =
    [
        new("angular", "Angular", """{"provider":"stackblitz","template":"angular-cli"}""", [".ts", ".html", ".css", ".scss", ".json"], IsActive: true),
        new("react", "React", """{"provider":"stackblitz","template":"node"}""", [".tsx", ".ts", ".jsx", ".js", ".css", ".json"], IsActive: false),
        new("vue", "Vue", """{"provider":"stackblitz","template":"node"}""", [".vue", ".ts", ".js", ".css", ".json"], IsActive: false),
        new("svelte", "Svelte", """{"provider":"stackblitz","template":"node"}""", [".svelte", ".ts", ".js", ".css", ".json"], IsActive: false),
    ];

    public static async Task SeedTechnologiesAsync(this IServiceProvider provider, CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = provider.CreateScope();
        IServiceProvider services = scope.ServiceProvider;
        ILogger logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("TechnologySeeder");

        try
        {
            ITechnologyService technologyService = services.GetRequiredService<ITechnologyService>();
            DateTime now = services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
            List<string> created = [];

            foreach (Seed seed in Technologies)
            {
                if (await technologyService.GetBySlug(seed.Slug, cancellationToken) is not null)
                    continue;

                await technologyService.Create(new CreateTechnologyCommand
                {
                    Slug = seed.Slug,
                    Name = seed.Name,
                    PreviewType = PreviewTypeEnum.SandboxWeb,
                    PreviewConfig = seed.PreviewConfig,
                    AllowedExtensions = seed.Extensions,
                    IsActive = seed.IsActive,
                }, now, cancellationToken);
                created.Add(seed.Slug);
            }

            if (created.Count == 0)
                return;

            await services.GetRequiredService<IUnitOfWork>().CommitAsync(cancellationToken);

            logger.LogInformation("Technologies seeded: {Slugs}.", string.Join(", ", created));
        }
        catch (Exception ex)
        {
            // Another instance starting at the same time may have inserted the same slugs first (unique
            // index): nothing is lost, the next start finds them.
            logger.LogWarning(ex, "Could not seed the technologies. Is the database reachable and up to date with GoArchUI.Core.Infra/Migrations?");
        }
    }
}

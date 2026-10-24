using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using GoArchUI.Core.Infra;

namespace GoArchUI.Core.Jobs.Auth;

/// <summary>
/// Deletes expired sessions and device trusts. Nothing reads them anymore (their cookies expired at
/// the same instant), but every login and refresh adds rows, so without this the tables only grow.
/// Safe on several instances at once: a row deleted twice is simply not found the second time.
/// </summary>
public class AuthCleanupJob(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<AuthCleanupJob> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(Interval, timeProvider);

        do
        {
            try
            {
                await CleanUpAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Must not escape: an unhandled exception in a BackgroundService stops the whole host.
                logger.LogError(ex, "Auth cleanup failed; retrying in {Interval}.", Interval);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task CleanUpAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        GoArchUIDbContext context = scope.ServiceProvider.GetRequiredService<GoArchUIDbContext>();
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        int sessions = await context.UserSessions
            .Where(s => s.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);

        int devices = await context.TrustedDevices
            .Where(d => d.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);

        if (sessions + devices > 0)
            logger.LogInformation("Auth cleanup removed {Sessions} expired sessions and {Devices} expired device trusts.", sessions, devices);
    }
}

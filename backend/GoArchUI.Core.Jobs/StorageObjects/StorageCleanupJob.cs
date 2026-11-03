using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

using GoArchUI.Core.App.Common.Storage;
using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.StorageObjects.Repository;
using GoArchUI.Core.Infra;

namespace GoArchUI.Core.Jobs.StorageObjects;

/// <summary>
/// Removes uploads that were never confirmed and confirmed files no preview uses (a removed preview or
/// a deleted component leaves its file behind). For each object the row goes first and the file
/// after: a row never points at a missing file, and a failure in between leaves at worst a file
/// without a row. An object that became referenced in the meantime fails the row's foreign key and
/// is skipped. Safe on several instances at once: a row deleted twice is simply not found.
/// </summary>
public class StorageCleanupJob(
    IServiceScopeFactory scopeFactory,
    IObjectStorage objectStorage,
    IOptions<StorageCleanupSettings> options,
    TimeProvider timeProvider,
    ILogger<StorageCleanupJob> logger) : BackgroundService
{
    private readonly StorageCleanupSettings _settings = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        TimeSpan interval = TimeSpan.FromMinutes(_settings.IntervalMinutes);
        using PeriodicTimer timer = new(interval, timeProvider);

        do
        {
            try
            {
                await CleanUpAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Must not escape: an unhandled exception in a BackgroundService stops the whole host.
                logger.LogError(ex, "Storage cleanup failed; retrying in {Interval}.", interval);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task CleanUpAsync(CancellationToken cancellationToken)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;
        DateTime pendingBefore = now.AddHours(-_settings.PendingHours);
        DateTime confirmedBefore = now.AddDays(-_settings.UnreferencedDays);

        int pending = await CleanUpInBatchesAsync(
            (repository, ct) => repository.ListExpiredPendingAsync(pendingBefore, _settings.BatchSize, ct), cancellationToken);
        int unreferenced = await CleanUpInBatchesAsync(
            (repository, ct) => repository.ListUnreferencedAsync(confirmedBefore, _settings.BatchSize, ct), cancellationToken);

        if (pending + unreferenced > 0)
            logger.LogInformation("Storage cleanup removed {Pending} unconfirmed uploads and {Unreferenced} unused files.", pending, unreferenced);
    }

    private async Task<int> CleanUpInBatchesAsync(
        Func<IStorageObjectRepository, CancellationToken, Task<IReadOnlyList<StorageObject>>> listBatch,
        CancellationToken cancellationToken)
    {
        int total = 0;

        while (true)
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            GoArchUIDbContext context = scope.ServiceProvider.GetRequiredService<GoArchUIDbContext>();
            IStorageObjectRepository repository = scope.ServiceProvider.GetRequiredService<IStorageObjectRepository>();

            IReadOnlyList<StorageObject> batch = await listBatch(repository, cancellationToken);

            int deleted = 0;
            foreach (StorageObject storageObject in batch)
            {
                if (await TryDeleteAsync(context, storageObject, cancellationToken))
                    deleted++;
            }
            total += deleted;

            // Skipped objects match the query again, so a batch that deleted nothing ends the run.
            if (batch.Count < _settings.BatchSize || deleted == 0)
                return total;
        }
    }

    private async Task<bool> TryDeleteAsync(GoArchUIDbContext context, StorageObject storageObject, CancellationToken cancellationToken)
    {
        int rows;
        try
        {
            rows = await context.StorageObjects
                .Where(s => s.Id == storageObject.Id)
                .ExecuteDeleteAsync(cancellationToken);
        }
        catch (Exception ex) when (IsForeignKeyViolation(ex))
        {
            logger.LogDebug("Storage object {Id} became referenced; kept.", storageObject.Id);
            return false;
        }

        await objectStorage.DeleteAsync(storageObject.ObjectKey, cancellationToken);
        return rows > 0;
    }

    private static bool IsForeignKeyViolation(Exception ex)
        => (ex as PostgresException ?? ex.InnerException as PostgresException)?.SqlState == PostgresErrorCodes.ForeignKeyViolation;
}

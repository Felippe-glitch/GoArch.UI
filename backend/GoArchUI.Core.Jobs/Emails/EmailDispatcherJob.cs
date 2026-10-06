using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;

using GoArchUI.Core.App.Common.Email;
using GoArchUI.Core.Infra;
using GoArchUI.Core.Infra.Emails.Entity;

namespace GoArchUI.Core.Jobs.Emails;

/// <summary>
/// Delivers the e-mail outbox. Every few seconds it locks a batch of due e-mails, sends them and
/// records each outcome. <c>FOR UPDATE SKIP LOCKED</c> lets several API instances run this job at
/// once without sending anything twice: each one skips the rows another instance already holds.
/// Delivery is at-least-once: a crash between sending and committing resends that batch.
/// </summary>
public class EmailDispatcherJob(
    IServiceScopeFactory scopeFactory,
    IEmailSender emailSender,
    TimeProvider timeProvider,
    ILogger<EmailDispatcherJob> logger) : BackgroundService
{
    private const int BatchSize = 10;
    private const int MaxAttempts = 5;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(PollInterval, timeProvider);

        do
        {
            try
            {
                // A full batch means more may be due right now: keep draining before waiting.
                while (await DispatchBatchAsync(stoppingToken) == BatchSize) { }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Database unreachable and the like. Must not escape: an unhandled exception in a
                // BackgroundService stops the whole host, API included.
                logger.LogError(ex, "E-mail dispatch failed; retrying in {Interval}.", PollInterval);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<int> DispatchBatchAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        GoArchUIDbContext context = scope.ServiceProvider.GetRequiredService<GoArchUIDbContext>();
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        // The row locks taken by the query below are held until this transaction ends.
        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        List<OutboxEmail> batch = await context.EmailOutbox
            .FromSqlRaw(LockDueBatchSql(context), TimestampParameter(now), BatchSize)
            .ToListAsync(cancellationToken);

        foreach (OutboxEmail email in batch)
        {
            try
            {
                await emailSender.SendAsync(email.ToMessage(), cancellationToken);
                email.MarkSent(now);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                email.MarkFailedAttempt(ex.Message, now, MaxAttempts);
                // Recipient and body stay out of the log; the id is enough to find the row.
                logger.LogWarning(
                    "Sending e-mail {EmailId} failed (attempt {Attempt} of {MaxAttempts}): {Reason}",
                    email.Id, email.Attempts, MaxAttempts, ex.Message);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return batch.Count;
    }

    private static string LockDueBatchSql(GoArchUIDbContext context)
    {
        IEntityType entity = context.Model.FindEntityType(typeof(OutboxEmail))!;
        string? schema = entity.GetSchema();
        string table = schema is null ? $"\"{entity.GetTableName()}\"" : $"\"{schema}\".\"{entity.GetTableName()}\"";

        // {{table}} is interpolated here; {0} and {1} are left for FromSqlRaw to turn into parameters.
        return $$"""
            SELECT * FROM {{table}}
            WHERE sent_at IS NULL AND failed_at IS NULL AND next_attempt_at <= {0}
            ORDER BY next_attempt_at
            LIMIT {1}
            FOR UPDATE SKIP LOCKED
            """;
    }

    // Raw SQL parameters bypass the UtcDateTimeConverter and default to timestamptz, which would be
    // compared with the timestamp column through the session time zone (and Npgsql rejects a
    // non-UTC DateTime there anyway). Typing it as timestamp, like the column, compares UTC to UTC.
    private static NpgsqlParameter TimestampParameter(DateTime utc) => new()
    {
        NpgsqlDbType = NpgsqlDbType.Timestamp,
        Value = DateTime.SpecifyKind(utc, DateTimeKind.Unspecified),
    };
}

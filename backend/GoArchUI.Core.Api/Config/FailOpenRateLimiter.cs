using System.Threading.RateLimiting;
using StackExchange.Redis;

namespace GoArchUI.Core.Api.Config;

/// <summary>
/// Wraps a limiter whose counters live in Redis and lets the request through when Redis can't
/// answer. Failing closed would turn a Redis outage into a full API outage; failing open only
/// loosens throttling for a while, and logins stay guarded by the per-account lockout, which
/// lives in PostgreSQL.
/// </summary>
public sealed class FailOpenRateLimiter(RateLimiter inner, ILogger logger) : RateLimiter
{
    private const long WarningIntervalMs = 30_000;

    // Shared by every partition: during an outage each request would otherwise log its own warning.
    private static long _lastWarningAt = -WarningIntervalMs;

    public override TimeSpan? IdleDuration => inner.IdleDuration;

    public override RateLimiterStatistics? GetStatistics() => inner.GetStatistics();

    protected override RateLimitLease AttemptAcquireCore(int permitCount)
    {
        try
        {
            return inner.AttemptAcquire(permitCount);
        }
        catch (Exception ex) when (IsStoreFailure(ex))
        {
            return Allow(ex);
        }
    }

    protected override async ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken)
    {
        try
        {
            return await inner.AcquireAsync(permitCount, cancellationToken);
        }
        catch (Exception ex) when (IsStoreFailure(ex))
        {
            return Allow(ex);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            inner.Dispose();
        base.Dispose(disposing);
    }

    protected override ValueTask DisposeAsyncCore() => inner.DisposeAsync();

    /// <summary>Redis unreachable or too slow; any other exception is a bug and should surface.</summary>
    private static bool IsStoreFailure(Exception ex) => ex is RedisException or TimeoutException;

    private RateLimitLease Allow(Exception ex)
    {
        long now = Environment.TickCount64;
        long last = Interlocked.Read(ref _lastWarningAt);
        if (now - last >= WarningIntervalMs && Interlocked.CompareExchange(ref _lastWarningAt, now, last) == last)
            logger.LogWarning(ex, "Rate limit store unavailable; letting requests through until it recovers.");

        return AllowedLease.Instance;
    }

    private sealed class AllowedLease : RateLimitLease
    {
        public static readonly AllowedLease Instance = new();

        public override bool IsAcquired => true;

        public override IEnumerable<string> MetadataNames => [];

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = null;
            return false;
        }
    }
}

using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace GoArchUI.Core.IoC.Config.Cache;

/// <summary>
/// Reports Redis as Degraded, never Unhealthy, when it doesn't answer: the API keeps working
/// without it (rate limiting fails open), so a load balancer probing /health must not pull every
/// instance out of rotation because of it. Degraded still answers 200 and says "Degraded".
/// </summary>
public class RedisHealthCheck(IConnectionMultiplexer redis) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            TimeSpan latency = await redis.GetDatabase().PingAsync();
            return HealthCheckResult.Healthy($"Redis answered in {latency.TotalMilliseconds:0.0} ms.");
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            return HealthCheckResult.Degraded("Redis is unreachable; rate limiting is letting requests through.", ex);
        }
    }
}

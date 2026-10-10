using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace GoArchUI.Core.IoC.Config.Cache;

/// <summary>
/// Redis holds state that every API instance must see the same way and that can be lost without
/// harm (rate limit counters). Optional: without <c>ConnectionStrings:Redis</c> nothing is
/// registered and each consumer falls back to in-process state, fine for a single instance.
/// </summary>
public static class RedisConfig
{
    public const string ConnectionStringName = "Redis";

    public static bool IsConfigured(IConfiguration configuration)
        => !string.IsNullOrWhiteSpace(configuration.GetConnectionString(ConnectionStringName));

    public static IServiceCollection AddRedis(this IServiceCollection services, IConfiguration configuration)
    {
        if (!IsConfigured(configuration))
            return services;

        ConfigurationOptions options = ConfigurationOptions.Parse(configuration.GetConnectionString(ConnectionStringName)!);
        // Start, and keep serving, while Redis is unreachable: the multiplexer reconnects in the
        // background and each consumer decides how to behave meanwhile (the rate limiter lets
        // requests through). Without this, a Redis outage at boot would keep the API down.
        options.AbortOnConnectFail = false;
        // While disconnected, fail each command at once instead of queueing it until the timeout:
        // the rate limiter calls Redis on every request (twice), so a queued outage would add
        // ~10 s to every response instead of just skipping the limit.
        options.BacklogPolicy = BacklogPolicy.FailFast;
        // Connected but slow is handled the same way: this Redis only holds throttling state,
        // and a check that takes longer than this is better skipped than waited for.
        options.SyncTimeout = 1000;
        options.AsyncTimeout = 1000;

        // One multiplexer per process: it is thread-safe and expensive to create.
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(options));
        services.AddHealthChecks().AddCheck<RedisHealthCheck>("redis");

        return services;
    }
}

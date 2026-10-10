using System.Threading.RateLimiting;

using Microsoft.AspNetCore.RateLimiting;
using RedisRateLimiting;
using StackExchange.Redis;

using GoArchUI.Core.IoC.Config.Cache;

namespace GoArchUI.Core.Api.Config;

/// <summary>
/// Global per-IP rate limiting, plus a stricter policy for the authentication endpoints. Values
/// live under <c>RateLimit</c>. Lives in the API project because it depends on the ASP.NET Core
/// framework (RateLimiting/HttpOverrides).
/// <para>
/// With <c>ConnectionStrings:Redis</c> the counters live in Redis, shared by every instance;
/// in memory, N instances behind a load balancer would each allow the full limit (N times the
/// intended rate, unevenly). Without it, in-process counters, fine for a single instance.
/// </para>
/// </summary>
public static class RateLimitConfig
{
    /// <summary>Name of the strict policy for the authentication endpoints.</summary>
    public const string AuthPolicyName = "auth";

    private const string GlobalPolicyKey = "global";

    public static IServiceCollection AddCustomRateLimiter(this IServiceCollection services, IConfiguration configuration)
    {
        int permitLimit = configuration.GetValue("RateLimit:PermitLimit", 100);
        TimeSpan window = TimeSpan.FromSeconds(configuration.GetValue("RateLimit:WindowSeconds", 60));
        int queueLimit = configuration.GetValue("RateLimit:QueueLimit", 0);

        // Strict policy for login/refresh/registration: reduces credential brute-forcing.
        int authPermitLimit = configuration.GetValue("RateLimit:Auth:PermitLimit", 10);
        TimeSpan authWindow = TimeSpan.FromSeconds(configuration.GetValue("RateLimit:Auth:WindowSeconds", 60));

        bool useRedis = RedisConfig.IsConfigured(configuration);

        // The real client IP (X-Forwarded-For) is already resolved by UseForwardedHeaders
        // configured in Program.cs; here we just partition by that IP.
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                CreatePartition(context, GlobalPolicyKey, permitLimit, window, queueLimit, useRedis));

            // Applied via [EnableRateLimiting("auth")]; stacks with the GlobalLimiter (the
            // request must pass both), narrowing authentication attempts further by IP.
            options.AddPolicy(AuthPolicyName, context =>
                CreatePartition(context, AuthPolicyName, authPermitLimit, authWindow, queueLimit: 0, useRedis));

            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();

                context.HttpContext.Response.ContentType = "application/problem+json";
                await context.HttpContext.Response.WriteAsync(
                    "{\"title\":\"Too many requests\",\"status\":429,\"detail\":\"Request limit exceeded. Please try again shortly.\"}",
                    cancellationToken);
            };
        });

        return services;
    }

    private static RateLimitPartition<string> CreatePartition(
        HttpContext context, string policy, int permitLimit, TimeSpan window, int queueLimit, bool useRedis)
    {
        string clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        if (!useRedis)
            return RateLimitPartition.GetFixedWindowLimiter(clientIp, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                QueueLimit = queueLimit,
                AutoReplenishment = true,
            });

        // Resolved here, while this request's services are alive: the limiter outlives the request.
        IConnectionMultiplexer redis = context.RequestServices.GetRequiredService<IConnectionMultiplexer>();
        ILogger logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(RateLimitConfig));

        // The partition key is also the Redis key, so every instance counts the same client together.
        // Sliding window: a fixed one lets a client spend the limit at the end of one window and
        // again at the start of the next, twice the rate in a few seconds.
        return RateLimitPartition.Get($"ratelimit:{policy}:{clientIp}", key =>
            new FailOpenRateLimiter(
                new RedisSlidingWindowRateLimiter<string>(key, new RedisSlidingWindowRateLimiterOptions
                {
                    ConnectionMultiplexerFactory = () => redis,
                    PermitLimit = permitLimit,
                    Window = window,
                }),
                logger));
    }
}

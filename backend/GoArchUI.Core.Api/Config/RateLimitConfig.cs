using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Threading.RateLimiting;

using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;
using RedisRateLimiting;
using StackExchange.Redis;

using GoArchUI.Core.IoC.Config.Cache;

namespace GoArchUI.Core.Api.Config;

/// <summary>
/// Global per-client rate limiting, plus a strict policy for credential checks (login, registration,
/// password change), a looser one for session upkeep (refresh, logout) and per-user ones for catalog
/// changes and uploads. Values live under <c>RateLimit</c>. A client is an IPv4 address or an IPv6 /64;
/// the per-user policies count the authenticated user instead, wherever they connect from (they fall
/// back to the client when there is no user). Lives in the API project because it depends on the
/// ASP.NET Core framework (RateLimiting/HttpOverrides).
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

    /// <summary>
    /// Name of the policy for refresh and logout. Kept apart from <see cref="AuthPolicyName"/> so that
    /// several users behind one NAT, each refreshing every few minutes, don't spend the login budget.
    /// </summary>
    public const string SessionPolicyName = "session";

    /// <summary>Author changes to the catalog, moderation, tag administration and upload confirmations.</summary>
    public const string CatalogWritePolicyName = "catalog-write";

    /// <summary>
    /// Pre-signed upload URLs. Tighter than <see cref="CatalogWritePolicyName"/>: each one lets the
    /// browser put up to 50 MB in the bucket.
    /// </summary>
    public const string UploadPolicyName = "uploads";

    private const string GlobalPolicyKey = "global";

    public static IServiceCollection AddCustomRateLimiter(this IServiceCollection services, IConfiguration configuration)
    {
        int permitLimit = configuration.GetValue("RateLimit:PermitLimit", 100);
        TimeSpan window = TimeSpan.FromSeconds(configuration.GetValue("RateLimit:WindowSeconds", 60));
        int queueLimit = configuration.GetValue("RateLimit:QueueLimit", 0);

        // Strict policy for login/refresh/registration: reduces credential brute-forcing.
        int authPermitLimit = configuration.GetValue("RateLimit:Auth:PermitLimit", 10);
        TimeSpan authWindow = TimeSpan.FromSeconds(configuration.GetValue("RateLimit:Auth:WindowSeconds", 60));

        // Refresh/logout: no password involved, so only abuse needs bounding, not guessing.
        int sessionPermitLimit = configuration.GetValue("RateLimit:Session:PermitLimit", 30);
        TimeSpan sessionWindow = TimeSpan.FromSeconds(configuration.GetValue("RateLimit:Session:WindowSeconds", 60));

        int catalogWritePermitLimit = configuration.GetValue("RateLimit:CatalogWrite:PermitLimit", 60);
        TimeSpan catalogWriteWindow = TimeSpan.FromSeconds(configuration.GetValue("RateLimit:CatalogWrite:WindowSeconds", 60));

        int uploadPermitLimit = configuration.GetValue("RateLimit:Uploads:PermitLimit", 20);
        TimeSpan uploadWindow = TimeSpan.FromSeconds(configuration.GetValue("RateLimit:Uploads:WindowSeconds", 600));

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

            options.AddPolicy(SessionPolicyName, context =>
                CreatePartition(context, SessionPolicyName, sessionPermitLimit, sessionWindow, queueLimit: 0, useRedis));

            options.AddPolicy(CatalogWritePolicyName, context =>
                CreatePartition(context, CatalogWritePolicyName, catalogWritePermitLimit, catalogWriteWindow, queueLimit: 0, useRedis, perUser: true));

            options.AddPolicy(UploadPolicyName, context =>
                CreatePartition(context, UploadPolicyName, uploadPermitLimit, uploadWindow, queueLimit: 0, useRedis, perUser: true));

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
        HttpContext context, string policy, int permitLimit, TimeSpan window, int queueLimit, bool useRedis, bool perUser = false)
    {
        // The user is known here only because UseRateLimiter runs after UseAuthentication (Program.cs).
        string client = (perUser ? UserKey(context.User) : null) ?? ClientKey(context.Connection.RemoteIpAddress);

        if (!useRedis)
            return RateLimitPartition.GetFixedWindowLimiter(client, _ => new FixedWindowRateLimiterOptions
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
        return RateLimitPartition.Get($"ratelimit:{policy}:{client}", key =>
            new FailOpenRateLimiter(
                new RedisSlidingWindowRateLimiter<string>(key, new RedisSlidingWindowRateLimiterOptions
                {
                    ConnectionMultiplexerFactory = () => redis,
                    PermitLimit = permitLimit,
                    Window = window,
                }),
                logger));
    }

    private static string? UserKey(ClaimsPrincipal user)
        => user.FindFirstValue(JwtRegisteredClaimNames.Sub) is { Length: > 0 } id ? $"user:{id}" : null;

    /// <summary>
    /// Who a request counts against. An IPv6 subscriber usually holds a whole /64 (2^64 addresses),
    /// so counting each address apart would hand anyone a fresh budget per request; the /64 is the
    /// smallest block one client can be assumed not to control more of.
    /// </summary>
    private static string ClientKey(IPAddress? address)
    {
        if (address is null)
            return "unknown";

        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
            return address.ToString();

        byte[] bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return $"{new IPAddress(bytes)}/64";
    }
}

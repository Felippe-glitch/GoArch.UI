using GoArchUI.Core.IoC;
using Serilog;

using GoArchUI.Core.Api.Config;
using GoArchUI.Core.Api.Middleware;
using GoArchUI.Core.IoC.Config;
using GoArchUI.Core.IoC.Config.Auth;
using GoArchUI.Core.IoC.Config.Database;
using GoArchUI.Core.IoC.Config.Technologies;
using GoArchUI.Core.IoC.Scalar.Config;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.Host.ConfigureSerilog(configuration, builder.Environment);
builder.Services.AddCommonServices(configuration, builder.Environment);
builder.Services.AddForwardedHeaders(configuration);
builder.Services.AddCustomRateLimiter(configuration);
builder.Services.AddRequestHardening(configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddOpenApi(options => options.AddBearerSecurity());

builder.Services
    .AddExceptionHandler<GlobalExceptionHandler>()
    .AddProblemDetails();

builder.Services.AddHealthChecks();

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter()));

var app = builder.Build();

// Must run first: it rewrites RemoteIpAddress/Scheme from X-Forwarded-*, so everything below
// (request logs, rate limiter, sessions) sees the real client instead of the proxy.
app.UseForwardedHeaders();
app.UseSecurityHeaders(app.Environment);
app.UseSerilogRequestLogging();
app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    // Tells browsers to use only https for this host from now on, so a later http link or a
    // network attacker can't downgrade them. Sent only on https responses (the proxy's scheme,
    // restored by UseForwardedHeaders).
    app.UseHsts();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "GoArchUI Core v1");
        c.RoutePrefix = "swagger";
    });

    app.UseApiDocumentation(configuration);
}

app.UseCors(CorsConfig.PolicyName);
// Authentication first, so the per-user rate limit policies see who is calling. Validating a JWT is
// cheap (signature and claims, no I/O), so requests over the limit still cost little.
app.UseAuthentication();
app.UseRateLimiter();
app.UseRequestTimeouts();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

await app.Services.MigrateDatabaseAsync();
await app.Services.SeedAdminAsync(configuration);
await app.Services.SeedTechnologiesAsync();

try
{
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}


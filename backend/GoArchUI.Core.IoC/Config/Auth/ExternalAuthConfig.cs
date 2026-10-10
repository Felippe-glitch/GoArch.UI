using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;

using AspNet.Security.OAuth.GitHub;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using GoArchUI.Core.App.Common.Settings;

namespace GoArchUI.Core.IoC.Config.Auth;

/// <summary>
/// Sign-in through GitHub and Google (OAuth 2.0 authorization code flow, run by the backend so the
/// client secret never reaches the browser). The handlers only prove who the user is and park the
/// result in the "External" cookie; the callback endpoint then opens one of our own sessions.
/// </summary>
public static class ExternalAuthConfig
{
    private const string GitHubEmailsEndpoint = "https://api.github.com/user/emails";

    /// <summary>
    /// Registers each provider only when its ClientId is configured, so the API still starts for
    /// whoever hasn't set up OAuth. The default scheme stays JwtBearer: these handlers are only
    /// reached through an explicit challenge.
    /// </summary>
    public static AuthenticationBuilder AddExternalProviders(this AuthenticationBuilder auth, IConfiguration configuration)
    {
        auth.AddCookie(ExternalAuthDefaults.CookieScheme, options =>
        {
            options.Cookie.Name = "goarch_external";
            options.Cookie.HttpOnly = true;
            // Not Strict: the redirect chain started on the provider's site, so the browser treats the
            // hop to our callback as cross-site and would withhold a Strict cookie.
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
        });

        if (ReadCredentials(configuration, ExternalAuthDefaults.GitHubScheme) is (string gitHubId, string gitHubSecret))
        {
            auth.AddGitHub(ExternalAuthDefaults.GitHubScheme, options =>
            {
                options.ClientId = gitHubId;
                options.ClientSecret = gitHubSecret;
                options.SignInScheme = ExternalAuthDefaults.CookieScheme;
                options.CallbackPath = $"{ExternalAuthDefaults.BasePath}/signin-github";
                options.UsePkce = true;
                // /user/emails, the only place that says which address is verified, needs this scope.
                options.Scope.Add("user:email");
                options.ClaimActions.MapJsonKey(ExternalAuthDefaults.AvatarClaim, "avatar_url");
                options.ClaimActions.MapJsonKey(ExternalAuthDefaults.ProfileUrlClaim, "html_url");
                options.Events.OnCreatingTicket = UseVerifiedPrimaryGitHubEmailAsync;
                options.Events.OnRemoteFailure = RedirectToFrontendLoginAsync;
            });
        }

        if (ReadCredentials(configuration, ExternalAuthDefaults.GoogleScheme) is (string googleId, string googleSecret))
        {
            auth.AddGoogle(ExternalAuthDefaults.GoogleScheme, options =>
            {
                options.ClientId = googleId;
                options.ClientSecret = googleSecret;
                options.SignInScheme = ExternalAuthDefaults.CookieScheme;
                options.CallbackPath = $"{ExternalAuthDefaults.BasePath}/signin-google";
                options.UsePkce = true;
                // Field names of the v3 userinfo endpoint the handler calls (v2 used "verified_email").
                options.ClaimActions.MapJsonKey(ExternalAuthDefaults.EmailVerifiedClaim, "email_verified");
                options.ClaimActions.MapJsonKey(ExternalAuthDefaults.AvatarClaim, "picture");
                options.Events.OnRemoteFailure = RedirectToFrontendLoginAsync;
            });
        }

        return auth;
    }

    /// <summary>Null when the provider is not set up; a ClientId without its secret is a mistake worth failing on.</summary>
    private static (string ClientId, string ClientSecret)? ReadCredentials(IConfiguration configuration, string provider)
    {
        string? clientId = configuration[$"Authentication:{provider}:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
            return null;

        string? clientSecret = configuration[$"Authentication:{provider}:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientSecret))
            throw new Exception($"'Authentication:{provider}:ClientId' is set but 'Authentication:{provider}:ClientSecret' is not.");

        return (clientId, clientSecret);
    }

    /// <summary>
    /// The "email" in GitHub's /user is the public profile address: often empty and silent on
    /// whether it was verified. The account's primary address, with its verification status, comes
    /// from /user/emails, and only a verified one is passed on.
    /// </summary>
    private static async Task UseVerifiedPrimaryGitHubEmailAsync(OAuthCreatingTicketContext context)
    {
        CancellationToken cancellationToken = context.HttpContext.RequestAborted;

        using HttpRequestMessage request = new(HttpMethod.Get, GitHubEmailsEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.AccessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        // GitHub rejects API calls without a User-Agent.
        request.Headers.UserAgent.ParseAdd("GoArchUI");

        using HttpResponseMessage response = await context.Backchannel.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
        using JsonDocument json = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);

        string? verifiedPrimary = json.RootElement.EnumerateArray()
            .Where(item => item.GetProperty("primary").GetBoolean() && item.GetProperty("verified").GetBoolean())
            .Select(item => item.GetProperty("email").GetString())
            .FirstOrDefault();

        ClaimsIdentity identity = context.Identity!;
        foreach (Claim unverified in identity.FindAll(ClaimTypes.Email).ToList())
            identity.RemoveClaim(unverified);

        if (!string.IsNullOrWhiteSpace(verifiedPrimary))
        {
            identity.AddClaim(new Claim(ClaimTypes.Email, verifiedPrimary));
            identity.AddClaim(new Claim(ExternalAuthDefaults.EmailVerifiedClaim, "true"));
        }
    }

    /// <summary>
    /// The user denied access on the provider, the state didn't match ("Correlation failed"), or the
    /// code exchange failed. Unhandled, the handler throws and the browser, mid-navigation, lands on a
    /// JSON 500; sending it back to the frontend login page is the useful answer.
    /// </summary>
    private static Task RedirectToFrontendLoginAsync(RemoteFailureContext context)
    {
        IServiceProvider services = context.HttpContext.RequestServices;

        services.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(ExternalAuthConfig))
            .LogInformation("External login via {Provider} failed at the provider step: {Reason}",
                context.Scheme.Name, context.Failure?.Message);

        FrontendSettings frontend = services.GetRequiredService<IOptions<FrontendSettings>>().Value;
        context.Response.Redirect(frontend.Url(
            $"{ExternalAuthDefaults.FrontendLoginPath}?error={ExternalAuthDefaults.LoginFailedError}"));
        context.HandleResponse();

        return Task.CompletedTask;
    }
}

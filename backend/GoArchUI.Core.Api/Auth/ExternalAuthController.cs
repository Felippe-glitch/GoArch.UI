using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

using GoArchUI.Core.Api.Config;
using GoArchUI.Core.Api.Extensions;
using GoArchUI.Core.App.Auth.Model;
using GoArchUI.Core.App.Auth.Service.Interface;
using GoArchUI.Core.App.Common.Settings;
using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.UserIdentities.Enums;
using GoArchUI.Core.IoC.Config.Auth;

namespace GoArchUI.Core.Api.Auth;

/// <summary>
/// Sign-in through GitHub or Google. Both routes are browser navigations (a link or
/// <c>window.location</c>, never fetch/XHR): they answer with redirects, never JSON, and the session
/// they open reaches the frontend only as the refresh token cookie, never in the URL.
/// </summary>
[ApiController]
[Route(ExternalAuthDefaults.BasePath)]
[AllowAnonymous]
[EnableRateLimiting(RateLimitConfig.AuthPolicyName)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ExternalAuthController(
    IAuthAppService authAppService,
    IAuthenticationSchemeProvider schemeProvider,
    IOptions<FrontendSettings> frontendOptions,
    ILogger<ExternalAuthController> logger) : ControllerBase
{
    private const string ProviderItem = "provider";
    private const string ReturnUrlItem = "returnUrl";

    private static readonly Dictionary<string, (string Scheme, AuthProviderEnum Provider)> Providers =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["github"] = (ExternalAuthDefaults.GitHubScheme, AuthProviderEnum.GitHub),
            ["google"] = (ExternalAuthDefaults.GoogleScheme, AuthProviderEnum.Google),
        };

    private FrontendSettings Frontend => frontendOptions.Value;

    /// <summary>Starts the sign-in on the provider (github or google).</summary>
    /// <param name="provider">github or google.</param>
    /// <param name="returnUrl">Frontend path to land on afterwards; anything but a local path becomes "/".</param>
    /// <remarks>404 when the provider is unknown or not configured on this server.</remarks>
    [HttpGet("{provider}")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Start(string provider, [FromQuery] string? returnUrl)
    {
        // Registered only when its ClientId is configured, so the dictionary alone isn't enough.
        if (!Providers.TryGetValue(provider, out var entry)
            || await schemeProvider.GetSchemeAsync(entry.Scheme) is null)
            return NotFound();

        AuthenticationProperties properties = new() { RedirectUri = Url.Action(nameof(Callback)) };
        // Round-trips inside the encrypted state, so the callback can trust both values.
        properties.Items[ProviderItem] = provider.ToLowerInvariant();
        properties.Items[ReturnUrlItem] = IsLocalPath(returnUrl) ? returnUrl : "/";

        return Challenge(properties, entry.Scheme);
    }

    /// <summary>Turns the provider's answer into a session and sends the browser back to the frontend.</summary>
    /// <remarks>Reached by redirect from the provider step, not called directly.</remarks>
    [HttpGet("callback")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    public async Task<IActionResult> Callback(CancellationToken cancellationToken)
    {
        AuthenticateResult external = await HttpContext.AuthenticateAsync(ExternalAuthDefaults.CookieScheme);
        // Single use, whatever happens next: the provider's answer must not outlive this request.
        await HttpContext.SignOutAsync(ExternalAuthDefaults.CookieScheme);

        if (!external.Succeeded
            || external.Properties.GetString(ProviderItem) is not { } providerKey
            || !Providers.TryGetValue(providerKey, out var entry))
            return RedirectToLoginWithError(ExternalAuthDefaults.LoginFailedError);

        string? returnUrl = external.Properties.GetString(ReturnUrlItem);

        try
        {
            ExternalLoginInfo info = ToLoginInfo(external.Principal, entry.Provider);
            AuthResult result = await authAppService.ExternalLoginAsync(info, HttpContext.GetClientInfo(), cancellationToken);

            RefreshTokenCookie.Append(HttpContext, result);
            return Redirect(Frontend.Url(IsLocalPath(returnUrl) ? returnUrl : "/"));
        }
        catch (ExternalAccountConflictException)
        {
            logger.LogInformation("External login via {Provider} refused: e-mail held by an unconfirmed account.", entry.Provider);
            return RedirectToLoginWithError(ExternalAuthDefaults.AccountExistsError);
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogInformation("External login via {Provider} refused: {Reason}", entry.Provider, ex.Message);
            return RedirectToLoginWithError(ExternalAuthDefaults.LoginFailedError);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Includes the unique index catching two simultaneous first sign-ins of the same person;
            // retrying finds the account the other one created. The browser still gets a redirect.
            logger.LogError(ex, "External login via {Provider} failed.", entry.Provider);
            return RedirectToLoginWithError(ExternalAuthDefaults.LoginFailedError);
        }
    }

    /// <summary>
    /// Reads the claims both handlers fill. NameIdentifier, Name and Email come from the handlers'
    /// own mappings; the urn:goarch:* ones from ExternalAuthConfig.
    /// </summary>
    private static ExternalLoginInfo ToLoginInfo(ClaimsPrincipal principal, AuthProviderEnum provider)
    {
        bool isGitHub = provider == AuthProviderEnum.GitHub;

        return new ExternalLoginInfo(
            Provider: provider,
            ProviderUserId: principal.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? throw new UnauthorizedAccessException("The provider did not identify the user."),
            Email: principal.FindFirstValue(ClaimTypes.Email),
            // GitHub's flag is ours ("true"); Google's is its JSON boolean as text ("True").
            EmailVerified: string.Equals(principal.FindFirstValue(ExternalAuthDefaults.EmailVerifiedClaim), "true", StringComparison.OrdinalIgnoreCase),
            // GitHub puts the login in Name and the full name in urn:github:name; Google has no login.
            Username: isGitHub ? principal.FindFirstValue(ClaimTypes.Name) : null,
            DisplayName: isGitHub ? principal.FindFirstValue("urn:github:name") : principal.FindFirstValue(ClaimTypes.Name),
            AvatarUrl: principal.FindFirstValue(ExternalAuthDefaults.AvatarClaim),
            ProfileUrl: principal.FindFirstValue(ExternalAuthDefaults.ProfileUrlClaim));
    }

    /// <summary>
    /// Only paths on the frontend itself: "//evil.com" and "/\evil.com" are protocol-relative URLs to
    /// another host, which would turn the login into an open redirect.
    /// </summary>
    private static bool IsLocalPath(string? url)
        => !string.IsNullOrEmpty(url) && url[0] == '/' && !url.StartsWith("//") && !url.StartsWith("/\\");

    /// <summary>Only a fixed error code goes in the URL, never an exception message.</summary>
    private RedirectResult RedirectToLoginWithError(string error)
        => Redirect(Frontend.Url($"{ExternalAuthDefaults.FrontendLoginPath}?error={error}"));
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using GoArchUI.Core.Api.Config;
using GoArchUI.Core.Api.Extensions;
using GoArchUI.Core.App.Auth.DataTransfer.Request;
using GoArchUI.Core.App.Auth.DataTransfer.Response;
using GoArchUI.Core.App.Auth.Model;
using GoArchUI.Core.App.Auth.Service.Interface;

namespace GoArchUI.Core.Api.Auth;

/// <summary>
/// Password login and the session lifecycle. The access token goes in the response body; the
/// refresh token only ever travels in an HttpOnly cookie scoped to these routes, out of reach
/// of page scripts.
/// </summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
[EnableRateLimiting(RateLimitConfig.AuthPolicyName)]
// Token responses must never be stored by browsers or proxies (RFC 6749 §5.1).
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthController(IAuthAppService authAppService, IHostEnvironment environment) : ControllerBase
{
    private const string RefreshCookieName = "goarch_refresh";
    // The browser sends the cookie to /api/auth/* only, never to the rest of the API.
    private const string RefreshCookiePath = "/api/auth";
    private const int MaxUserAgentLength = 512;

    /// <summary>Signs in with e-mail or username and password.</summary>
    /// <remarks>Also sets the refresh token cookie. Every failure answers the same 401.</remarks>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AccessTokenResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
        => IssueTokens(await authAppService.LoginAsync(request, GetClientInfo(), cancellationToken));

    /// <summary>Trades the refresh token cookie for a new token pair.</summary>
    /// <remarks>The presented refresh token stops working; presenting it again revokes every session.</remarks>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AccessTokenResponse>> Refresh(CancellationToken cancellationToken)
    {
        if (!TryGetRefreshToken(out string refreshToken))
            return Unauthorized();

        return IssueTokens(await authAppService.RefreshAsync(refreshToken, GetClientInfo(), cancellationToken));
    }

    /// <summary>Ends the current session.</summary>
    /// <remarks>Always succeeds, with or without a valid cookie.</remarks>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (TryGetRefreshToken(out string refreshToken))
            await authAppService.LogoutAsync(refreshToken, cancellationToken);

        DeleteRefreshCookie();
        return NoContent();
    }

    /// <summary>Ends every session of the authenticated user, on all devices.</summary>
    [HttpPost("logout-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        await authAppService.LogoutAllAsync(User.GetUserId(), cancellationToken);

        DeleteRefreshCookie();
        return NoContent();
    }

    private ActionResult<AccessTokenResponse> IssueTokens(AuthResult result)
    {
        Response.Cookies.Append(RefreshCookieName, result.RefreshToken, BuildRefreshCookieOptions(result.RefreshExpiresAt));

        return Ok(new AccessTokenResponse
        {
            AccessToken = result.AccessToken.Token,
            ExpiresAt = result.AccessToken.ExpiresAt,
        });
    }

    private bool TryGetRefreshToken(out string refreshToken)
    {
        refreshToken = Request.Cookies[RefreshCookieName] ?? string.Empty;
        return refreshToken.Length > 0;
    }
    private void DeleteRefreshCookie()
        => Response.Cookies.Delete(RefreshCookieName, BuildRefreshCookieOptions(expires: null));

    private CookieOptions BuildRefreshCookieOptions(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        // Plain http is tolerated only in local development.
        Secure = Request.IsHttps || !environment.IsDevelopment(),
        SameSite = SameSiteMode.Strict,
        Path = RefreshCookiePath,
        Expires = expires,
    };

    private ClientInfo GetClientInfo()
    {
        string userAgent = Request.Headers.UserAgent.ToString();
        if (userAgent.Length > MaxUserAgentLength)
            userAgent = userAgent[..MaxUserAgentLength];

        // RemoteIpAddress is already the real client: UseForwardedHeaders resolved X-Forwarded-For.
        return new ClientInfo(HttpContext.Connection.RemoteIpAddress, userAgent.Length > 0 ? userAgent : null);
    }
}

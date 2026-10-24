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
// Token responses must never be stored by browsers or proxies (RFC 6749 §5.1).
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthController(IAuthAppService authAppService) : ControllerBase
{
    /// <summary>Signs in with e-mail or username and password.</summary>
    /// <remarks>
    /// Also sets the refresh token cookie, and on a browser's first successful login the device cookie
    /// that keeps it out of lockouts caused by guesses made elsewhere. Every failure answers the same 401.
    /// </remarks>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitConfig.AuthPolicyName)]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AccessTokenResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
        => IssueTokens(await authAppService.LoginAsync(
            request, TrustedDeviceCookie.Read(Request), HttpContext.GetClientInfo(), cancellationToken));

    /// <summary>Trades the refresh token cookie for a new token pair.</summary>
    /// <remarks>
    /// The presented refresh token stops working; presenting it again later revokes every session.
    /// A 401 also clears the cookie, so the browser stops presenting a token that is no good anymore.
    /// </remarks>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitConfig.SessionPolicyName)]
    [ProducesResponseType<AccessTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AccessTokenResponse>> Refresh(CancellationToken cancellationToken)
    {
        if (!RefreshTokenCookie.TryRead(Request, out string refreshToken))
            return Unauthorized();

        try
        {
            return IssueTokens(await authAppService.RefreshAsync(refreshToken, HttpContext.GetClientInfo(), cancellationToken));
        }
        catch (UnauthorizedAccessException ex)
        {
            // Answered here, not by the exception handler: it clears the response headers, and the
            // cookie deletion with them. A dead token left in place would come back on every refresh.
            RefreshTokenCookie.Delete(HttpContext);
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Unauthorized.", detail: ex.Message);
        }
    }

    /// <summary>Ends the current session.</summary>
    /// <remarks>Always succeeds, with or without a valid cookie.</remarks>
    [HttpPost("logout")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitConfig.SessionPolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (RefreshTokenCookie.TryRead(Request, out string refreshToken))
            await authAppService.LogoutAsync(refreshToken, cancellationToken);

        RefreshTokenCookie.Delete(HttpContext);
        return NoContent();
    }

    /// <summary>Ends every session of the authenticated user, on all devices.</summary>
    [HttpPost("logout-all")]
    [EnableRateLimiting(RateLimitConfig.SessionPolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        await authAppService.LogoutAllAsync(User.GetUserId(), cancellationToken);

        RefreshTokenCookie.Delete(HttpContext);
        return NoContent();
    }

    private ActionResult<AccessTokenResponse> IssueTokens(AuthResult result)
    {
        RefreshTokenCookie.Append(HttpContext, result);

        if (result.NewTrustedDevice is not null)
            TrustedDeviceCookie.Append(HttpContext, result.NewTrustedDevice);

        return Ok(new AccessTokenResponse
        {
            AccessToken = result.AccessToken.Token,
            ExpiresAt = result.AccessToken.ExpiresAt,
        });
    }
}

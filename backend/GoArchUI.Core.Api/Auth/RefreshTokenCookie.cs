using GoArchUI.Core.App.Auth.Model;

namespace GoArchUI.Core.Api.Auth;

/// <summary>
/// The refresh token's only transport, shared by password and external login. HttpOnly keeps it
/// out of reach of page scripts; the path limits it to the auth routes.
/// </summary>
public static class RefreshTokenCookie
{
    private const string Name = "goarch_refresh";
    // The browser sends the cookie to /api/auth/* only, never to the rest of the API.
    private const string Path = "/api/auth";

    public static bool TryRead(HttpRequest request, out string refreshToken)
    {
        refreshToken = request.Cookies[Name] ?? string.Empty;
        return refreshToken.Length > 0;
    }

    public static void Append(HttpContext context, AuthResult result)
        => context.Response.Cookies.Append(Name, result.RefreshToken, BuildOptions(context, result.RefreshExpiresAt));

    /// <summary>Same options as <see cref="Append"/>: the browser only drops a cookie whose path matches.</summary>
    public static void Delete(HttpContext context)
        => context.Response.Cookies.Delete(Name, BuildOptions(context, expires: null));

    private static CookieOptions BuildOptions(HttpContext context, DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        // Plain http is tolerated only in local development.
        Secure = context.Request.IsHttps || !context.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment(),
        // Also set by the external login callback at the end of a cross-site redirect chain: browsers
        // store it there all the same, Strict only limits when it is sent back.
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expires,
    };
}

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
        => context.Response.Cookies.Append(Name, result.RefreshToken, AuthCookieOptions.Build(context, Path, result.RefreshExpiresAt));

    /// <summary>Same options as <see cref="Append"/>: the browser only drops a cookie whose path matches.</summary>
    public static void Delete(HttpContext context)
        => context.Response.Cookies.Delete(Name, AuthCookieOptions.Build(context, Path, expires: null));
}

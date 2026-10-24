using GoArchUI.Core.App.Auth.Model;

namespace GoArchUI.Core.Api.Auth;

/// <summary>
/// Marks a browser where the user already signed in with the right password, so its failed logins
/// are counted apart from everyone else's (see <c>TrustedDevice</c>). Only the login route reads it.
/// It opens nothing by itself: the password is still checked on every login.
/// </summary>
public static class TrustedDeviceCookie
{
    private const string Name = "goarch_device";
    private const string Path = "/api/auth/login";

    /// <summary>The cookie's value, or null when the browser sent none.</summary>
    public static string? Read(HttpRequest request)
        => request.Cookies[Name] is { Length: > 0 } token ? token : null;

    public static void Append(HttpContext context, DeviceTrust device)
        => context.Response.Cookies.Append(Name, device.Token, AuthCookieOptions.Build(context, Path, device.ExpiresAt));
}

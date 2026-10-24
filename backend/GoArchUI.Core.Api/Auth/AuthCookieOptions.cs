namespace GoArchUI.Core.Api.Auth;

/// <summary>Options shared by the auth cookies: script-proof, https-only outside development, same-site only.</summary>
internal static class AuthCookieOptions
{
    public static CookieOptions Build(HttpContext context, string path, DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        // Plain http is tolerated only in local development.
        Secure = context.Request.IsHttps || !context.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment(),
        // Also set by the external login callback at the end of a cross-site redirect chain: browsers
        // store it there all the same, Strict only limits when it is sent back.
        SameSite = SameSiteMode.Strict,
        Path = path,
        Expires = expires,
    };
}

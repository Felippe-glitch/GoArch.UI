namespace GoArchUI.Core.IoC.Config.Auth;

/// <summary>Names shared by the external provider handlers (IoC) and the external login controller (Api).</summary>
public static class ExternalAuthDefaults
{
    /// <summary>Short-lived cookie holding the provider's answer until our callback turns it into a session.</summary>
    public const string CookieScheme = "External";
    public const string GitHubScheme = "GitHub";
    public const string GoogleScheme = "Google";

    /// <summary>Claims normalized across providers, so the callback reads both the same way.</summary>
    public const string EmailVerifiedClaim = "urn:goarch:email_verified";
    public const string AvatarClaim = "urn:goarch:avatar";
    public const string ProfileUrlClaim = "urn:goarch:profile_url";

    /// <summary>
    /// Under /api so the provider callbacks go through the same proxy and rules as the rest of the
    /// API. Each provider's callback URL registered there must match exactly.
    /// </summary>
    public const string BasePath = "/api/auth/external";

    /// <summary>Frontend page that shows external login errors, read from <c>?error=</c>.</summary>
    public const string FrontendLoginPath = "/login";
    public const string LoginFailedError = "external_login_failed";
    public const string AccountExistsError = "account_exists";
}

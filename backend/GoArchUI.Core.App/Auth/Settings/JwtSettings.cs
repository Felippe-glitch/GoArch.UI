using System.Text;

namespace GoArchUI.Core.App.Auth.Settings;

/// <summary>JWT signing/validation parameters (the <c>Jwt</c> configuration section).</summary>
public class JwtSettings
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "GoArchUI";
    public string Audience { get; set; } = "GoArchUI";
    /// <summary>Access token lifetime, in minutes (short-lived; default: 15).</summary>
    public int ExpirationMinutes { get; set; } = 15;
    /// <summary>
    /// Refresh token lifetime, in days (default: 7). Refresh tokens are opaque (see
    /// <see cref="Tokens.OpaqueToken"/>), not JWTs, so they carry no issuer/audience of their own.
    /// </summary>
    public int RefreshExpirationDays { get; set; } = 7;

    /// <summary>
    /// Longest a login lasts, in days (default: 30), however often it is refreshed: each refresh
    /// extends the session by <see cref="RefreshExpirationDays"/>, never past this. A stolen refresh
    /// token kept alive by refreshing still dies here.
    /// </summary>
    public int SessionMaxLifetimeDays { get; set; } = 30;

    /// <summary>
    /// Seconds after a refresh during which the replaced token gets a plain 401 instead of being
    /// treated as stolen (default: 30). Covers a retry whose response was lost and two tabs that read
    /// the cookie at nearly the same time; later on, the old token coming back revokes every session.
    /// </summary>
    public int RotationGraceSeconds { get; set; } = 30;

    /// <summary>
    /// Minimum size of the signing key, in bytes. This is the HMAC-SHA256 block size: a
    /// smaller key adds no entropy beyond its own length and weakens the signature.
    /// </summary>
    public const int MinimumSigningKeyBytes = 32;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Key);

    /// <summary>Size of the key in UTF-8 bytes — the same encoding used to sign.</summary>
    public int SigningKeyBytes => Encoding.UTF8.GetByteCount(Key ?? string.Empty);

    public bool HasSufficientKeyStrength => SigningKeyBytes >= MinimumSigningKeyBytes;
}

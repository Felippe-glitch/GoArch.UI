namespace GoArchUI.Core.Domain.UserSessions.Enums;

/// <summary>
/// Why a session stopped working. Only <see cref="Rotated"/> means a newer token replaced this one,
/// so only a rotated token coming back proves that a copy of it is in someone else's hands; every
/// other reason is an ordinary end that a stale cookie may still point at.
/// </summary>
public enum SessionRevocationReasonEnum
{
    /// <summary>Traded for a new refresh token (the normal refresh).</summary>
    Rotated = 0,
    /// <summary>The user signed out on this device.</summary>
    Logout = 1,
    /// <summary>The user signed out of every device.</summary>
    LogoutEverywhere = 2,
    /// <summary>Presented after its expiration.</summary>
    Expired = 3,
    /// <summary>The account was suspended, deactivated or deleted.</summary>
    AccountInactive = 4,
    /// <summary>The password changed, which ends every other session.</summary>
    PasswordChanged = 5,
    /// <summary>A rotated token came back: every session of the user was ended.</summary>
    TokenReuse = 6,
    /// <summary>Ended before revocation reasons were recorded.</summary>
    Unknown = 7,
}

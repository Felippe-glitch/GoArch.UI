using System;

namespace GoArchUI.Core.App.Auth.Settings;

/// <summary>
/// Login lockout (the <c>RateLimit:Auth</c> section). <see cref="LockoutAttempts"/> wrong passwords
/// within <see cref="LockoutMinutes"/> lock for <see cref="LockoutMinutes"/>: the account for every
/// untrusted client, or only the trusted device they came from.
/// </summary>
public class LockoutSettings
{
    public int LockoutAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;

    /// <summary>How long a browser stays trusted after a successful password login, in days (default: 180).</summary>
    public int TrustedDeviceDays { get; set; } = 180;
}

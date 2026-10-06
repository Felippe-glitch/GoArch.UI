using System;

namespace GoArchUI.Core.App.Auth.Settings;

/// <summary>
/// Acount lockout settings. This class is used to configure the lockout behavor of the application.
/// It is used by the AuthService to determine if a user should be locked out after a certain number of failed login attempts.
/// </summary>
public class LockoutSettings
{
    public int LockoutAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
}

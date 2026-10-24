using GoArchUI.Core.Domain.TrustedDevices.Entity;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.Domain.Users.Service;

/// <summary>A successful password login.</summary>
/// <param name="User">Who signed in.</param>
/// <param name="TrustedDevice">
/// The trusted device the login came from, or null for an untrusted client: the caller then trusts
/// this device from now on, since its owner just proved the password.
/// </param>
public sealed record AuthenticationResult(User User, TrustedDevice TrustedDevice);

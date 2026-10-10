using GoArchUI.Core.Domain.UserIdentities.Enums;

namespace GoArchUI.Core.App.Auth.Model;

/// <summary>
/// What the provider confirmed about the user, read by the API from the temporary external cookie.
/// The provider's own access token stays out of it: it was only needed to read the profile.
/// </summary>
public sealed record ExternalLoginInfo(
    AuthProviderEnum Provider,
    string ProviderUserId,
    string Email,
    bool EmailVerified,
    string Username,
    string DisplayName,
    string AvatarUrl,
    string ProfileUrl);

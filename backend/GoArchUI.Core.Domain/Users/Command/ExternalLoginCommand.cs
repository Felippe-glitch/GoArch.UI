using GoArchUI.Core.Domain.UserIdentities.Enums;

namespace GoArchUI.Core.Domain.Users.Command;

/// <summary>
/// What an external provider (GitHub, Google) vouched for after the user signed in there. Only
/// <see cref="ProviderUserId"/> is stable; the other fields are a copy of the provider profile and
/// may change between logins.
/// </summary>
public record ExternalLoginCommand
{
    public AuthProviderEnum Provider { get; set; }
    public string ProviderUserId { get; set; }
    public string Email { get; set; }
    /// <summary>True only when the provider itself confirmed <see cref="Email"/>.</summary>
    public bool EmailVerified { get; set; }
    /// <summary>The provider login (GitHub); null when the provider has none (Google).</summary>
    public string Username { get; set; }
    public string DisplayName { get; set; }
    public string AvatarUrl { get; set; }
    /// <summary>Public profile page on the provider (GitHub).</summary>
    public string ProfileUrl { get; set; }
}

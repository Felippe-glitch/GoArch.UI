using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Users.Entity;

/// <summary>
/// A sign-in through an external provider. A user may hold several identities,
/// but each (<see cref="Provider"/>, <see cref="ProviderUserId"/>) pair belongs to exactly one user.
/// </summary>
public class UserIdentity
{
    public const int ProviderUserIdMaxLength = 255;
    public const int ProviderEmailMaxLength = 255;
    public const int ProviderUsernameMaxLength = 255;

    public virtual Guid Id { get; protected set; }
    public virtual Guid UserId { get; protected set; }
    public virtual AuthProvider Provider { get; protected set; }
    public virtual string ProviderUserId { get; protected set; }
    public virtual string ProviderEmail { get; protected set; }
    public virtual string ProviderUsername { get; protected set; }
    public virtual string ProviderAvatarUrl { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }
    public virtual DateTime? LastLoginAt { get; protected set; }

    protected UserIdentity() { }

    internal UserIdentity(
        Guid userId,
        AuthProvider provider,
        string providerUserId,
        string providerEmail,
        string providerUsername,
        string providerAvatarUrl)
    {
        if (string.IsNullOrWhiteSpace(providerUserId))
            throw new ArgumentException("Provider user id cannot be empty.");
        if (providerUserId.Length > ProviderUserIdMaxLength)
            throw new ArgumentException($"Provider user id cannot exceed {ProviderUserIdMaxLength} characters.");

        Id = Guid.CreateVersion7();
        UserId = userId;
        Provider = provider;
        ProviderUserId = providerUserId;
        CreatedAt = DateTime.UtcNow;
        UpdateProviderProfile(providerEmail, providerUsername, providerAvatarUrl);
    }

    /// <summary>Refreshes the snapshot of the provider's profile, which may change between logins.</summary>
    public virtual void UpdateProviderProfile(string providerEmail, string providerUsername, string providerAvatarUrl)
    {
        if (providerEmail?.Length > ProviderEmailMaxLength)
            throw new ArgumentException($"Provider email cannot exceed {ProviderEmailMaxLength} characters.");
        if (providerUsername?.Length > ProviderUsernameMaxLength)
            throw new ArgumentException($"Provider username cannot exceed {ProviderUsernameMaxLength} characters.");

        ProviderEmail = providerEmail;
        ProviderUsername = providerUsername;
        ProviderAvatarUrl = providerAvatarUrl;
    }

    public virtual void RegisterLogin() => LastLoginAt = DateTime.UtcNow;
}

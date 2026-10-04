using System.Net;

using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Users.Entity;

public class User
{
    public const int UsernameMaxLength = 50;
    public const int DisplayNameMaxLength = 100;
    public const int EmailMaxLength = 255;
    public const int PasswordHashMaxLength = 255;

    private readonly List<UserIdentity> _identities = [];
    private readonly List<UserSession> _sessions = [];
    private readonly List<EmailVerificationToken> _emailVerificationTokens = [];
    private readonly List<PasswordResetToken> _passwordResetTokens = [];

    public virtual Guid Id { get; protected set; }
    public virtual string Username { get; protected set; }
    public virtual string DisplayName { get; protected set; }
    public virtual string Email { get; protected set; }
    public virtual string PasswordHash { get; protected set; }
    public virtual bool EmailVerified { get; protected set; }
    public virtual string AvatarUrl { get; protected set; }
    public virtual string Bio { get; protected set; }
    public virtual string WebsiteUrl { get; protected set; }
    public virtual string GithubUrl { get; protected set; }
    public virtual string LinkedinUrl { get; protected set; }
    public virtual UserStatus Status { get; protected set; }
    public virtual UserRole Role { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }
    public virtual DateTime UpdatedAt { get; protected set; }
    public virtual DateTime? LastLoginAt { get; protected set; }
    public virtual DateTime? DeletedAt { get; protected set; }

    public virtual UserSettings Settings { get; protected set; }
    public virtual IReadOnlyCollection<UserIdentity> Identities => _identities.AsReadOnly();
    public virtual IReadOnlyCollection<UserSession> Sessions => _sessions.AsReadOnly();
    public virtual IReadOnlyCollection<EmailVerificationToken> EmailVerificationTokens => _emailVerificationTokens.AsReadOnly();
    public virtual IReadOnlyCollection<PasswordResetToken> PasswordResetTokens => _passwordResetTokens.AsReadOnly();

    public virtual bool IsActive => Status == UserStatus.Active;

    protected User() { }

    /// <summary>
    /// Creates an active user with default settings. <paramref name="passwordHash"/> arrives already
    /// hashed, or <c>null</c> for accounts that only sign in through external providers.
    /// </summary>
    public User(string username, string displayName, string email, string passwordHash, UserRole role)
    {
        Id = Guid.CreateVersion7();
        SetUsername(username);
        SetDisplayName(displayName);
        SetEmail(email);
        if (passwordHash is not null)
            SetPasswordHash(passwordHash);
        SetRole(role);
        Status = UserStatus.Active;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
        Settings = new UserSettings(Id);
    }

    public static string NormalizeUsername(string username) => (username ?? string.Empty).Trim().ToLowerInvariant();

    public static string NormalizeEmail(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    public virtual void SetUsername(string username)
    {
        string normalized = NormalizeUsername(username);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new ArgumentException("Username cannot be empty.");
        if (normalized.Length > UsernameMaxLength)
            throw new ArgumentException($"Username cannot exceed {UsernameMaxLength} characters.");

        Username = normalized;
        Touch();
    }

    public virtual void SetDisplayName(string displayName)
    {
        string trimmed = (displayName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            throw new ArgumentException("Display name cannot be empty.");
        if (trimmed.Length > DisplayNameMaxLength)
            throw new ArgumentException($"Display name cannot exceed {DisplayNameMaxLength} characters.");

        DisplayName = trimmed;
        Touch();
    }

    /// <summary>Changing the email invalidates its previous verification.</summary>
    public virtual void SetEmail(string email)
    {
        string normalized = NormalizeEmail(email);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new ArgumentException("Email cannot be empty.");
        if (normalized.Length > EmailMaxLength)
            throw new ArgumentException($"Email cannot exceed {EmailMaxLength} characters.");

        if (Email != normalized)
            EmailVerified = false;

        Email = normalized;
        Touch();
    }

    public virtual void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash) || passwordHash.Length > PasswordHashMaxLength)
            throw new ArgumentException("Invalid password hash.");

        PasswordHash = passwordHash;
        Touch();
    }

    public virtual void UpdateProfile(string avatarUrl, string bio, string websiteUrl, string githubUrl, string linkedinUrl)
    {
        AvatarUrl = NullIfBlank(avatarUrl);
        Bio = NullIfBlank(bio);
        WebsiteUrl = NullIfBlank(websiteUrl);
        GithubUrl = NullIfBlank(githubUrl);
        LinkedinUrl = NullIfBlank(linkedinUrl);
        Touch();
    }

    public virtual void SetRole(UserRole role)
    {
        Role = role;
        Touch();
    }

    public virtual void VerifyEmail()
    {
        if (EmailVerified) return;

        EmailVerified = true;
        Touch();
    }

    public virtual void Activate() => ChangeStatus(UserStatus.Active);

    public virtual void Suspend() => ChangeStatus(UserStatus.Suspended);

    public virtual void Deactivate() => ChangeStatus(UserStatus.Inactive);

    /// <summary>Soft delete: the row is kept, flagged as <see cref="UserStatus.Deleted"/>.</summary>
    public virtual void Delete()
    {
        if (Status == UserStatus.Deleted) return;

        Status = UserStatus.Deleted;
        DeletedAt = DateTime.UtcNow;
        Touch();
    }

    public virtual void RegisterLogin() => LastLoginAt = DateTime.UtcNow;

    public virtual UserIdentity LinkIdentity(
        AuthProvider provider,
        string providerUserId,
        string providerEmail = null,
        string providerUsername = null,
        string providerAvatarUrl = null)
    {
        if (_identities.Any(i => i.Provider == provider && i.ProviderUserId == providerUserId))
            throw new InvalidOperationException($"Identity {provider}/{providerUserId} is already linked to this user.");

        UserIdentity identity = new(Id, provider, providerUserId, providerEmail, providerUsername, providerAvatarUrl);
        _identities.Add(identity);
        Touch();
        return identity;
    }

    public virtual UserSession StartSession(string refreshTokenHash, DateTime expiresAt, IPAddress ipAddress = null, string userAgent = null)
    {
        UserSession session = new(Id, refreshTokenHash, expiresAt, ipAddress, userAgent);
        _sessions.Add(session);
        return session;
    }

    public virtual EmailVerificationToken IssueEmailVerificationToken(string tokenHash, DateTime expiresAt)
    {
        EmailVerificationToken token = new(Id, tokenHash, expiresAt);
        _emailVerificationTokens.Add(token);
        return token;
    }

    public virtual PasswordResetToken IssuePasswordResetToken(string tokenHash, DateTime expiresAt)
    {
        PasswordResetToken token = new(Id, tokenHash, expiresAt);
        _passwordResetTokens.Add(token);
        return token;
    }

    private void ChangeStatus(UserStatus status)
    {
        if (Status == UserStatus.Deleted)
            throw new InvalidOperationException("A deleted user cannot change status.");
        if (Status == status) return;

        Status = status;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;

    private static string NullIfBlank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

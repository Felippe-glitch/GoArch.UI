using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.EmailVerificationTokens.Entity;
using GoArchUI.Core.Domain.PasswordResetTokens.Entity;
using GoArchUI.Core.Domain.UserIdentities.Entity;
using GoArchUI.Core.Domain.UserIdentities.Enums;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.UserSessions.Entity;
using GoArchUI.Core.Domain.UserSettings.Entity;

namespace GoArchUI.Core.Domain.Users.Entity;

public class User
{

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
    public virtual UserStatusEnum Status { get; protected set; }
    public virtual UserRoleEnum Role { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }
    public virtual DateTime UpdatedAt { get; protected set; }
    public virtual DateTime? LastLoginAt { get; protected set; }
    public virtual DateTime? DeletedAt { get; protected set; }
    public virtual int FailedLoginCount { get; protected set; }
    public virtual DateTime? LockoutEnd { get; protected set; }
    public virtual UserSetting Settings { get; protected set; }

    public const int UsernameMaxLength = 50;
    public const int DisplayNameMaxLength = 100;
    public const int EmailMaxLength = 255;
    public const int PasswordHashMaxLength = 255;
    public const int PasswordMinLength = 8;
    /// <summary>BCrypt ignores everything past the 72nd byte, so a longer password would only look stronger.</summary>
    public const int PasswordMaxBytes = 72;

    /// <summary>Shared with the request DTOs so the API rejects the same usernames the domain does.</summary>
    public const string UsernamePattern = @"^[a-zA-Z0-9]+([-_][a-zA-Z0-9]+)*$";

    private readonly List<UserIdentity> _identities = [];
    private readonly List<UserSession> _sessions = [];
    private readonly List<EmailVerificationToken> _emailVerificationTokens = [];
    private readonly List<PasswordResetToken> _passwordResetTokens = [];
    public virtual IReadOnlyCollection<UserIdentity> Identities => _identities.AsReadOnly();
    public virtual IReadOnlyCollection<UserSession> Sessions => _sessions.AsReadOnly();
    public virtual IReadOnlyCollection<EmailVerificationToken> EmailVerificationTokens => _emailVerificationTokens.AsReadOnly();
    public virtual IReadOnlyCollection<PasswordResetToken> PasswordResetTokens => _passwordResetTokens.AsReadOnly();

    public virtual bool IsActive => Status == UserStatusEnum.Active;
    public virtual bool IsLockedOut(DateTime utcNow) => LockoutEnd.HasValue && LockoutEnd.Value > utcNow;

    protected User() { }

    public User(string username, string displayName, string email, string passwordHash, UserRoleEnum role)
    {
        Id = Guid.CreateVersion7();
        SetUsername(username);
        SetDisplayName(displayName);
        SetEmail(email);
        if (passwordHash is not null)
            SetPasswordHash(passwordHash);
        SetRole(role);
        Status = UserStatusEnum.Active;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
        Settings = new UserSetting(Id);
    }

    public static string NormalizeUsername(string username) => (username ?? string.Empty).Trim().ToLowerInvariant();

    public static string NormalizeEmail(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>
    /// Regular expression for validating usernames.
    /// Rules:
    /// - Only allows alphanumeric characters (a-z, A-Z, 0-9), hyphens (-), and underscores (_).
    /// - Must start and end with an alphanumeric character.
    /// - Cannot contain consecutive hyphens or underscores.
    /// </summary>
    private static readonly Regex UsernameRegex = new Regex(
        UsernamePattern,
        RegexOptions.Compiled
    );

    /// <summary>Unicode letters/digits; words separated by a single space, hyphen, apostrophe, dot or ". " (initials).</summary>
    private static readonly Regex DisplayNameRegex = new Regex(
        @"^[\p{L}\p{M}\p{N}]+((\. |[ '\-.])[\p{L}\p{M}\p{N}]+)*\.?$",
        RegexOptions.Compiled
    );

    /// <summary>
    /// Structural sanity check only (single @, no whitespace, dotted domain). Real validity
    /// is proven by the email verification flow.
    /// </summary>
    private static readonly Regex EmailRegex = new Regex(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled
    );

    /// <summary>Runs of characters a username cannot hold; each run becomes a single separator.</summary>
    private static readonly Regex UsernameInvalidRunRegex = new Regex(
        @"[^a-z0-9-]+",
        RegexOptions.Compiled
    );

    /// <summary>Consecutive separators, which <see cref="UsernameRegex"/> rejects.</summary>
    private static readonly Regex UsernameSeparatorRunRegex = new Regex(
        @"[-_]{2,}",
        RegexOptions.Compiled
    );

    /// <summary>
    /// Turns free text (a provider login, the local part of an email) into a username that
    /// <see cref="SetUsername"/> accepts, at most <see cref="UsernameMaxLength"/> minus
    /// <paramref name="reservedLength"/> characters long so a numeric suffix still fits.
    /// Returns null when nothing usable is left (e.g. a seed made only of symbols).
    /// </summary>
    public static string ToUsernameCandidate(string seed, int reservedLength = 0)
    {
        if (reservedLength < 0 || reservedLength >= UsernameMaxLength)
            throw new ArgumentOutOfRangeException(nameof(reservedLength));
        string decomposed = NormalizeUsername(seed).Normalize(NormalizationForm.FormD);
        string withoutAccents = new(decomposed
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray());

        string candidate = UsernameInvalidRunRegex.Replace(withoutAccents, "_");
        candidate = UsernameSeparatorRunRegex.Replace(candidate, "_").Trim('-', '_');

        int maxLength = UsernameMaxLength - reservedLength;
        if (candidate.Length > maxLength)
            candidate = candidate[..maxLength].TrimEnd('-', '_');

        return candidate.Length == 0 ? null : candidate;
    }

    /// <summary>
    /// Whether <see cref="SetDisplayName"/> would accept the value. Lets callers holding text they
    /// don't control (a provider profile name) pick a fallback instead of failing.
    /// </summary>
    public static bool IsValidDisplayName(string displayName)
    {
        string trimmed = (displayName ?? string.Empty).Trim();
        return trimmed.Length > 0
               && trimmed.Length <= DisplayNameMaxLength
               && DisplayNameRegex.IsMatch(trimmed);
    }

    public virtual void SetUsername(string username)
    {
        string normalized = NormalizeUsername(username);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new ArgumentException("Username cannot be empty.");
        if (normalized.Length > UsernameMaxLength)
            throw new ArgumentException($"Username cannot exceed {UsernameMaxLength} characters.");
        if (!UsernameRegex.IsMatch(normalized))
            throw new BusinessRuleException("Username can only contain alphanumeric characters separated by single hyphens or underscores, and cannot begin or end with one.");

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
        if (!DisplayNameRegex.IsMatch(trimmed))
            throw new BusinessRuleException("Display name can only contain letters and digits separated by single spaces, hyphens, apostrophes or dots.");

        DisplayName = trimmed;
        Touch();
    }

    public virtual void SetEmail(string email)
    {
        string normalized = NormalizeEmail(email);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new ArgumentException("Email cannot be empty.");
        if (normalized.Length > EmailMaxLength)
            throw new ArgumentException($"Email cannot exceed {EmailMaxLength} characters.");
        if (!EmailRegex.IsMatch(normalized))
            throw new BusinessRuleException("Invalid email format.");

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

    public virtual void UpdateProfile(string displayName, string avatarUrl, string bio, string websiteUrl, string githubUrl, string linkedinUrl)
    {
        SetDisplayName(displayName);
        AvatarUrl = NullIfBlank(avatarUrl);
        Bio = NullIfBlank(bio);
        WebsiteUrl = NullIfBlank(websiteUrl);
        GithubUrl = NullIfBlank(githubUrl);
        LinkedinUrl = NullIfBlank(linkedinUrl);
        Touch();
    }

    public virtual void SetRole(UserRoleEnum role)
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

    public virtual void RegisterFailedLogin(int maxAttempts, TimeSpan lockoutDuration, DateTime utcNow)
    {
        if (maxAttempts < 1)
            throw new ArgumentOutOfRangeException(nameof(maxAttempts), "maxAttempts must be greater than 0.");
        FailedLoginCount++;
        if (FailedLoginCount >= maxAttempts)
        {
            LockoutEnd = utcNow.Add(lockoutDuration);
            FailedLoginCount = 0;
        }
        Touch();
    }

    public virtual void Activate() => ChangeStatus(UserStatusEnum.Active);

    public virtual void Suspend() => ChangeStatus(UserStatusEnum.Suspended);

    public virtual void Deactivate() => ChangeStatus(UserStatusEnum.Inactive);

    public virtual void Delete()
    {
        if (Status == UserStatusEnum.Deleted) return;

        Status = UserStatusEnum.Deleted;
        DeletedAt = DateTime.UtcNow;
        Touch();
    }

    public virtual void RegisterLogin()
    {
        LastLoginAt = DateTime.UtcNow;
        FailedLoginCount = 0;
        LockoutEnd = null;
        Touch();
    }

    public virtual UserIdentity LinkIdentity(
        AuthProviderEnum provider,
        string providerUserId,
        string providerEmail = null,
        string providerUsername = null,
        string providerAvatarUrl = null)
    {
        if (_identities.Any(i => i.Provider == provider && i.ProviderUserId == providerUserId))
            throw new BusinessRuleException($"Identity {provider}/{providerUserId} is already linked to this user.");

        UserIdentity identity = new(Id, provider, providerUserId, providerEmail, providerUsername, providerAvatarUrl);
        _identities.Add(identity);
        Touch();
        return identity;
    }

    public virtual UserIdentity FindIdentity(AuthProviderEnum provider, string providerUserId)
        => _identities.SingleOrDefault(i => i.Provider == provider && i.ProviderUserId == providerUserId);

    public virtual UserSession StartSession(string refreshTokenHash, DateTime expiresAt, DateTime utcNow, IPAddress ipAddress = null, string userAgent = null)
    {
        UserSession session = new(Id, refreshTokenHash, expiresAt, utcNow, ipAddress, userAgent);
        _sessions.Add(session);
        return session;
    }

    public virtual void RevokeAllSessions()
    {
        foreach (UserSession session in _sessions)
        {
            session.Revoke();
        }
    }

    public virtual UserSession FindSession(string refreshTokenHash)
    {
        return _sessions.SingleOrDefault(x => x.RefreshTokenHash == refreshTokenHash);
    }
    
    public virtual EmailVerificationToken IssueEmailVerificationToken(string tokenHash, DateTime expiresAt, DateTime utcNow)
    {
        EmailVerificationToken token = new(Id, tokenHash, expiresAt, utcNow);
        _emailVerificationTokens.Add(token);
        return token;
    }

    public virtual EmailVerificationToken FindEmailVerificationToken(string tokenHash)
        => _emailVerificationTokens.SingleOrDefault(t => t.TokenHash == tokenHash);

    public virtual PasswordResetToken IssuePasswordResetToken(string tokenHash, DateTime expiresAt)
    {
        PasswordResetToken token = new(Id, tokenHash, expiresAt);
        _passwordResetTokens.Add(token);
        return token;
    }

    private void ChangeStatus(UserStatusEnum status)
    {
        if (Status == UserStatusEnum.Deleted)
            throw new BusinessRuleException("A deleted user cannot change status.");
        if (Status == status) return;

        Status = status;
        Touch();
    }


    private void Touch() => UpdatedAt = DateTime.UtcNow;

    private static string NullIfBlank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

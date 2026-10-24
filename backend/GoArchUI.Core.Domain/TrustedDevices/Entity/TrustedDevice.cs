namespace GoArchUI.Core.Domain.TrustedDevices.Entity;

/// <summary>
/// A browser where the user already signed in with the right password, recognized by a device
/// cookie (only its hash is stored). Failed logins from it are counted and locked out on their own,
/// apart from the account-wide lockout every other client shares: someone guessing passwords
/// elsewhere can lock the account for strangers, but not for the owner's usual devices (OWASP
/// "device cookies").
/// <para>
/// Grants no access by itself: a password is still required on every login.
/// </para>
/// </summary>
public class TrustedDevice
{

    public virtual Guid Id { get; protected set; }
    public virtual Guid UserId { get; protected set; }
    public virtual string TokenHash { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }
    public virtual DateTime ExpiresAt { get; protected set; }
    public virtual DateTime? LastUsedAt { get; protected set; }
    /// <summary>Only ever grows through <c>IUserRepository.RegisterFailedDeviceLoginAsync</c>, atomically in the database.</summary>
    public virtual int FailedLoginCount { get; protected set; }
    public virtual DateTime? LastFailedLoginAt { get; protected set; }
    public virtual DateTime? LockoutEnd { get; protected set; }

    public const int TokenHashMaxLength = 255;

    protected TrustedDevice() { }

    internal TrustedDevice(Guid userId, string tokenHash, DateTime expiresAt, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(tokenHash) || tokenHash.Length > TokenHashMaxLength)
            throw new ArgumentException("Invalid device token hash.");

        Id = Guid.CreateVersion7();
        UserId = userId;
        TokenHash = tokenHash;
        // The caller's clock, the one expiresAt was computed from (same reason as UserSession).
        CreatedAt = utcNow;

        if (expiresAt <= CreatedAt)
            throw new ArgumentException("Device trust expiration must be in the future.");

        ExpiresAt = expiresAt;
    }

    public virtual bool IsExpired(DateTime utcNow) => ExpiresAt <= utcNow;

    public virtual bool IsLockedOut(DateTime utcNow) => LockoutEnd.HasValue && LockoutEnd.Value > utcNow;

    /// <summary>A successful login from this device: clears its own failures, never the account's.</summary>
    public virtual void RegisterLogin(DateTime utcNow)
    {
        LastUsedAt = utcNow;
        FailedLoginCount = 0;
        LastFailedLoginAt = null;
        LockoutEnd = null;
    }
}

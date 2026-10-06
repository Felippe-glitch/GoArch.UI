using System.Net;

namespace GoArchUI.Core.Domain.UserSessions.Entity;

/// <summary>A refresh-token session. Only the token's hash is stored, never the token itself.</summary>
public class UserSession
{

    public virtual Guid Id { get; protected set; }
    public virtual Guid UserId { get; protected set; }
    public virtual string RefreshTokenHash { get; protected set; }
    public virtual IPAddress IpAddress { get; protected set; }
    public virtual string UserAgent { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }
    public virtual DateTime ExpiresAt { get; protected set; }
    public virtual DateTime? RevokedAt { get; protected set; }

    public const int RefreshTokenHashMaxLength = 255;
    
    protected UserSession() { }

    internal UserSession(Guid userId, string refreshTokenHash, DateTime expiresAt, DateTime utcNow, IPAddress ipAddress, string userAgent)
    {
        if (string.IsNullOrWhiteSpace(refreshTokenHash) || refreshTokenHash.Length > RefreshTokenHashMaxLength)
            throw new ArgumentException("Invalid refresh token hash.");

        Id = Guid.CreateVersion7();
        UserId = userId;
        RefreshTokenHash = refreshTokenHash;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        // The caller's clock, the one expiresAt was computed from. DateTime.UtcNow here would
        // compare instants from two different clocks (and break under a fake one in tests).
        CreatedAt = utcNow;

        if (expiresAt <= CreatedAt)
            throw new ArgumentException("Session expiration must be in the future.");

        ExpiresAt = expiresAt;
    }

    public virtual bool IsRevoked => RevokedAt is not null;

    public virtual bool IsActive(DateTime utcNow) => !IsRevoked && ExpiresAt > utcNow;

    public virtual void Revoke()
    {
        if (IsRevoked) return;

        RevokedAt = DateTime.UtcNow;
    }
}

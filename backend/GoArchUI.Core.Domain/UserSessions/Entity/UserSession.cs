using System.Net;
using GoArchUI.Core.Domain.UserSessions.Enums;

namespace GoArchUI.Core.Domain.UserSessions.Entity;

/// <summary>
/// A refresh-token session. Only the token's hash is stored, never the token itself. Each refresh
/// replaces the session with a new one of the same <see cref="FamilyId"/>, which keeps the
/// <see cref="AbsoluteExpiresAt"/> of the login that started it.
/// </summary>
public class UserSession
{

    public virtual Guid Id { get; protected set; }
    public virtual Guid UserId { get; protected set; }
    /// <summary>Id of the first session of the chain, i.e. of the login. Shared by every rotation.</summary>
    public virtual Guid FamilyId { get; protected set; }
    public virtual string RefreshTokenHash { get; protected set; }
    public virtual IPAddress IpAddress { get; protected set; }
    public virtual string UserAgent { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }
    public virtual DateTime ExpiresAt { get; protected set; }
    /// <summary>No rotation extends the chain past this instant: the user must sign in again.</summary>
    public virtual DateTime AbsoluteExpiresAt { get; protected set; }
    public virtual DateTime? RevokedAt { get; protected set; }
    public virtual SessionRevocationReasonEnum? RevocationReason { get; protected set; }

    public const int RefreshTokenHashMaxLength = 255;

    protected UserSession() { }

    /// <summary>
    /// <paramref name="familyId"/> is null for a login (the session starts its own family);
    /// <paramref name="expiresAt"/> is capped at <paramref name="absoluteExpiresAt"/>.
    /// </summary>
    internal UserSession(
        Guid userId,
        string refreshTokenHash,
        DateTime expiresAt,
        DateTime absoluteExpiresAt,
        Guid? familyId,
        DateTime utcNow,
        IPAddress ipAddress,
        string userAgent)
    {
        if (string.IsNullOrWhiteSpace(refreshTokenHash) || refreshTokenHash.Length > RefreshTokenHashMaxLength)
            throw new ArgumentException("Invalid refresh token hash.");

        Id = Guid.CreateVersion7();
        UserId = userId;
        FamilyId = familyId ?? Id;
        RefreshTokenHash = refreshTokenHash;
        IpAddress = ipAddress;
        UserAgent = userAgent;
        // The caller's clock, the one expiresAt was computed from. DateTime.UtcNow here would
        // compare instants from two different clocks (and break under a fake one in tests).
        CreatedAt = utcNow;

        if (expiresAt <= CreatedAt || absoluteExpiresAt <= CreatedAt)
            throw new ArgumentException("Session expiration must be in the future.");

        AbsoluteExpiresAt = absoluteExpiresAt;
        ExpiresAt = expiresAt < absoluteExpiresAt ? expiresAt : absoluteExpiresAt;
    }

    public virtual bool IsRevoked => RevokedAt is not null;

    public virtual bool IsActive(DateTime utcNow) => !IsRevoked && ExpiresAt > utcNow;

    /// <summary>Whether a newer token replaced this one (and not, say, a logout).</summary>
    public virtual bool WasRotated => RevocationReason == SessionRevocationReasonEnum.Rotated;

    /// <summary>Ends the session. An already revoked one keeps its original time and reason.</summary>
    public virtual void Revoke(SessionRevocationReasonEnum reason, DateTime utcNow)
    {
        if (IsRevoked) return;

        RevokedAt = utcNow;
        RevocationReason = reason;
    }
}

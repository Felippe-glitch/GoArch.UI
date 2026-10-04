namespace GoArchUI.Core.Domain.Users.Entity;

/// <summary>Single-use email verification token. Only its hash is stored.</summary>
public class EmailVerificationToken
{
    public const int TokenHashMaxLength = 255;

    public virtual Guid Id { get; protected set; }
    public virtual Guid UserId { get; protected set; }
    public virtual string TokenHash { get; protected set; }
    public virtual DateTime ExpiresAt { get; protected set; }
    public virtual DateTime? UsedAt { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }

    protected EmailVerificationToken() { }

    internal EmailVerificationToken(Guid userId, string tokenHash, DateTime expiresAt)
    {
        if (string.IsNullOrWhiteSpace(tokenHash) || tokenHash.Length > TokenHashMaxLength)
            throw new ArgumentException("Invalid token hash.");

        Id = Guid.CreateVersion7();
        UserId = userId;
        TokenHash = tokenHash;
        CreatedAt = DateTime.UtcNow;

        if (expiresAt <= CreatedAt)
            throw new ArgumentException("Token expiration must be in the future.");

        ExpiresAt = expiresAt;
    }

    public virtual bool IsUsed => UsedAt is not null;

    public virtual bool IsValid(DateTime utcNow) => !IsUsed && ExpiresAt > utcNow;

    public virtual void MarkAsUsed()
    {
        if (!IsValid(DateTime.UtcNow))
            throw new InvalidOperationException("Token is expired or has already been used.");

        UsedAt = DateTime.UtcNow;
    }
}

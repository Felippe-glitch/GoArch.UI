using GoArchUI.Core.CrossCutting.Exceptions;

namespace GoArchUI.Core.Domain.EmailVerificationTokens.Entity;

public class EmailVerificationToken
{

    public virtual Guid Id { get; protected set; }
    public virtual Guid UserId { get; protected set; }
    public virtual string TokenHash { get; protected set; }
    public virtual DateTime ExpiresAt { get; protected set; }
    public virtual DateTime? UsedAt { get; protected set; }
    public virtual DateTime CreatedAt { get; protected set; }

    public const int TokenHashMaxLength = 255;
    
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
            throw new BusinessRuleException("Token is expired or has already been used.");

        UsedAt = DateTime.UtcNow;
    }
}

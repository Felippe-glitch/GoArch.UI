using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.EmailVerificationTokens.Entity;
using GoArchUI.Core.Domain.Tests.Users;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.Domain.Tests.EmailVerificationTokens.Entity;

public class EmailVerificationTokenTests
{
    [Fact]
    public void Issue_CreatesValidToken()
    {
        User user = UserFactory.Create();
        DateTime expiresAt = DateTime.UtcNow.AddHours(24);
        DateTime before = DateTime.UtcNow;

        EmailVerificationToken token = user.IssueEmailVerificationToken("token-hash", expiresAt);

        Assert.Equal(7, token.Id.Version);
        Assert.Equal(user.Id, token.UserId);
        Assert.Equal("token-hash", token.TokenHash);
        Assert.Equal(expiresAt, token.ExpiresAt);
        Assert.InRange(token.CreatedAt, before, DateTime.UtcNow);
        Assert.Null(token.UsedAt);
        Assert.False(token.IsUsed);
        Assert.True(token.IsValid(DateTime.UtcNow));
        Assert.Same(token, Assert.Single(user.EmailVerificationTokens));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Issue_WithoutTokenHash_ThrowsArgumentException(string? tokenHash)
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.IssueEmailVerificationToken(tokenHash, DateTime.UtcNow.AddHours(24)));
        Assert.Empty(user.EmailVerificationTokens);
    }

    [Fact]
    public void Issue_WithTooLongTokenHash_ThrowsArgumentException()
    {
        User user = UserFactory.Create();
        string tokenHash = new('h', EmailVerificationToken.TokenHashMaxLength + 1);

        Assert.Throws<ArgumentException>(() => user.IssueEmailVerificationToken(tokenHash, DateTime.UtcNow.AddHours(24)));
    }

    [Fact]
    public void Issue_WithExpirationInThePast_ThrowsArgumentException()
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.IssueEmailVerificationToken("token-hash", DateTime.UtcNow.AddMinutes(-1)));
        Assert.Empty(user.EmailVerificationTokens);
    }

    [Fact]
    public void IsValid_ReturnsFalseFromExpirationOnwards()
    {
        EmailVerificationToken token = UserFactory.Create().IssueEmailVerificationToken("token-hash", DateTime.UtcNow.AddHours(24));

        Assert.True(token.IsValid(token.ExpiresAt.AddTicks(-1)));
        Assert.False(token.IsValid(token.ExpiresAt));
    }

    [Fact]
    public void MarkAsUsed_ConsumesToken()
    {
        EmailVerificationToken token = UserFactory.Create().IssueEmailVerificationToken("token-hash", DateTime.UtcNow.AddHours(24));
        DateTime before = DateTime.UtcNow;

        token.MarkAsUsed();

        Assert.True(token.IsUsed);
        Assert.NotNull(token.UsedAt);
        Assert.InRange(token.UsedAt.Value, before, DateTime.UtcNow);
        Assert.False(token.IsValid(DateTime.UtcNow));
    }

    [Fact]
    public void MarkAsUsed_WhenAlreadyUsed_ThrowsBusinessRuleException()
    {
        EmailVerificationToken token = UserFactory.Create().IssueEmailVerificationToken("token-hash", DateTime.UtcNow.AddHours(24));
        token.MarkAsUsed();
        DateTime? usedAt = token.UsedAt;

        BusinessRuleException exception = Assert.Throws<BusinessRuleException>(token.MarkAsUsed);

        Assert.Equal("Token is expired or has already been used.", exception.Message);
        Assert.Equal(usedAt, token.UsedAt);
    }
}

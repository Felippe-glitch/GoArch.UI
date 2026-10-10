using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.EmailVerificationTokens.Entity;
using GoArchUI.Core.Domain.Tests.Users;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.Domain.Tests.EmailVerificationTokens.Entity;

public class EmailVerificationTokenTests
{
    private static EmailVerificationToken IssueValidToken(DateTime now)
        => UserFactory.Create().IssueEmailVerificationToken("token-hash", now.AddHours(24), now);

    [Fact]
    public void Issue_CreatesValidToken()
    {
        User user = UserFactory.Create();
        DateTime now = DateTime.UtcNow;
        DateTime expiresAt = now.AddHours(24);

        EmailVerificationToken token = user.IssueEmailVerificationToken("token-hash", expiresAt, now);

        Assert.Equal(7, token.Id.Version);
        Assert.Equal(user.Id, token.UserId);
        Assert.Equal("token-hash", token.TokenHash);
        Assert.Equal(expiresAt, token.ExpiresAt);
        Assert.Equal(now, token.CreatedAt);
        Assert.Null(token.UsedAt);
        Assert.False(token.IsUsed);
        Assert.True(token.IsValid(now));
        Assert.Same(token, Assert.Single(user.EmailVerificationTokens));
    }

    [Fact]
    public void Issue_FollowsTheCallerClockNotTheMachineClock()
    {
        DateTime now = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        EmailVerificationToken token = IssueValidToken(now);

        Assert.Equal(now, token.CreatedAt);
        Assert.True(token.IsValid(now));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Issue_WithoutTokenHash_ThrowsArgumentException(string? tokenHash)
    {
        User user = UserFactory.Create();
        DateTime now = DateTime.UtcNow;

        Assert.Throws<ArgumentException>(() => user.IssueEmailVerificationToken(tokenHash, now.AddHours(24), now));
        Assert.Empty(user.EmailVerificationTokens);
    }

    [Fact]
    public void Issue_WithTooLongTokenHash_ThrowsArgumentException()
    {
        User user = UserFactory.Create();
        string tokenHash = new('h', EmailVerificationToken.TokenHashMaxLength + 1);
        DateTime now = DateTime.UtcNow;

        Assert.Throws<ArgumentException>(() => user.IssueEmailVerificationToken(tokenHash, now.AddHours(24), now));
    }

    [Fact]
    public void Issue_WithExpirationInThePast_ThrowsArgumentException()
    {
        User user = UserFactory.Create();
        DateTime now = DateTime.UtcNow;

        Assert.Throws<ArgumentException>(() => user.IssueEmailVerificationToken("token-hash", now.AddMinutes(-1), now));
        Assert.Empty(user.EmailVerificationTokens);
    }

    [Fact]
    public void IsValid_ReturnsFalseFromExpirationOnwards()
    {
        EmailVerificationToken token = IssueValidToken(DateTime.UtcNow);

        Assert.True(token.IsValid(token.ExpiresAt.AddTicks(-1)));
        Assert.False(token.IsValid(token.ExpiresAt));
    }

    [Fact]
    public void MarkAsUsed_ConsumesToken()
    {
        DateTime now = DateTime.UtcNow;
        EmailVerificationToken token = IssueValidToken(now);
        DateTime usedAt = now.AddMinutes(5);

        token.MarkAsUsed(usedAt);

        Assert.True(token.IsUsed);
        Assert.Equal(usedAt, token.UsedAt);
        Assert.False(token.IsValid(usedAt));
    }

    [Fact]
    public void MarkAsUsed_WhenAlreadyUsed_ThrowsBusinessRuleException()
    {
        DateTime now = DateTime.UtcNow;
        EmailVerificationToken token = IssueValidToken(now);
        token.MarkAsUsed(now);

        BusinessRuleException exception = Assert.Throws<BusinessRuleException>(() => token.MarkAsUsed(now.AddMinutes(1)));

        Assert.Equal("Token is expired or has already been used.", exception.Message);
        Assert.Equal(now, token.UsedAt);
    }

    [Fact]
    public void MarkAsUsed_WhenExpired_ThrowsBusinessRuleException()
    {
        EmailVerificationToken token = IssueValidToken(DateTime.UtcNow);

        Assert.Throws<BusinessRuleException>(() => token.MarkAsUsed(token.ExpiresAt));
        Assert.Null(token.UsedAt);
    }
}

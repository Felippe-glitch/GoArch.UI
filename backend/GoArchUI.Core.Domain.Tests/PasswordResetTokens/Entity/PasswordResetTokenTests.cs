using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.PasswordResetTokens.Entity;
using GoArchUI.Core.Domain.Tests.Users;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.Domain.Tests.PasswordResetTokens.Entity;

public class PasswordResetTokenTests
{
    [Fact]
    public void Issue_CreatesValidToken()
    {
        User user = UserFactory.Create();
        DateTime expiresAt = DateTime.UtcNow.AddMinutes(30);
        DateTime before = DateTime.UtcNow;

        PasswordResetToken token = user.IssuePasswordResetToken("token-hash", expiresAt);

        Assert.Equal(7, token.Id.Version);
        Assert.Equal(user.Id, token.UserId);
        Assert.Equal("token-hash", token.TokenHash);
        Assert.Equal(expiresAt, token.ExpiresAt);
        Assert.InRange(token.CreatedAt, before, DateTime.UtcNow);
        Assert.Null(token.UsedAt);
        Assert.False(token.IsUsed);
        Assert.True(token.IsValid(DateTime.UtcNow));
        Assert.Same(token, Assert.Single(user.PasswordResetTokens));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Issue_WithoutTokenHash_ThrowsArgumentException(string? tokenHash)
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.IssuePasswordResetToken(tokenHash, DateTime.UtcNow.AddMinutes(30)));
        Assert.Empty(user.PasswordResetTokens);
    }

    [Fact]
    public void Issue_WithTooLongTokenHash_ThrowsArgumentException()
    {
        User user = UserFactory.Create();
        string tokenHash = new('h', PasswordResetToken.TokenHashMaxLength + 1);

        Assert.Throws<ArgumentException>(() => user.IssuePasswordResetToken(tokenHash, DateTime.UtcNow.AddMinutes(30)));
    }

    [Fact]
    public void Issue_WithExpirationInThePast_ThrowsArgumentException()
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.IssuePasswordResetToken("token-hash", DateTime.UtcNow.AddMinutes(-1)));
        Assert.Empty(user.PasswordResetTokens);
    }

    [Fact]
    public void IsValid_ReturnsFalseFromExpirationOnwards()
    {
        PasswordResetToken token = UserFactory.Create().IssuePasswordResetToken("token-hash", DateTime.UtcNow.AddMinutes(30));

        Assert.True(token.IsValid(token.ExpiresAt.AddTicks(-1)));
        Assert.False(token.IsValid(token.ExpiresAt));
    }

    [Fact]
    public void MarkAsUsed_ConsumesToken()
    {
        PasswordResetToken token = UserFactory.Create().IssuePasswordResetToken("token-hash", DateTime.UtcNow.AddMinutes(30));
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
        PasswordResetToken token = UserFactory.Create().IssuePasswordResetToken("token-hash", DateTime.UtcNow.AddMinutes(30));
        token.MarkAsUsed();
        DateTime? usedAt = token.UsedAt;

        BusinessRuleException exception = Assert.Throws<BusinessRuleException>(token.MarkAsUsed);

        Assert.Equal("Token is expired or has already been used.", exception.Message);
        Assert.Equal(usedAt, token.UsedAt);
    }
}

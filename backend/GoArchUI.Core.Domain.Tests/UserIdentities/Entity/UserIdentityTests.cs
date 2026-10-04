using GoArchUI.Core.Domain.Tests.Users;
using GoArchUI.Core.Domain.UserIdentities.Entity;
using GoArchUI.Core.Domain.UserIdentities.Enums;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.Domain.Tests.UserIdentities.Entity;

public class UserIdentityTests
{
    [Fact]
    public void LinkIdentity_CreatesIdentityWithProviderProfile()
    {
        User user = UserFactory.Create();
        DateTime before = DateTime.UtcNow;

        UserIdentity identity = user.LinkIdentity(
            AuthProviderEnum.GitHub,
            "12345",
            "alice@users.noreply.github.com",
            "alice-gh",
            "https://avatars.example/alice.png");

        Assert.Equal(7, identity.Id.Version);
        Assert.Equal(user.Id, identity.UserId);
        Assert.Equal(AuthProviderEnum.GitHub, identity.Provider);
        Assert.Equal("12345", identity.ProviderUserId);
        Assert.Equal("alice@users.noreply.github.com", identity.ProviderEmail);
        Assert.Equal("alice-gh", identity.ProviderUsername);
        Assert.Equal("https://avatars.example/alice.png", identity.ProviderAvatarUrl);
        Assert.InRange(identity.CreatedAt, before, DateTime.UtcNow);
        Assert.Null(identity.LastLoginAt);
    }

    [Fact]
    public void LinkIdentity_WithoutProviderProfile_LeavesItEmpty()
    {
        UserIdentity identity = UserFactory.Create().LinkIdentity(AuthProviderEnum.Google, "google-1");

        Assert.Null(identity.ProviderEmail);
        Assert.Null(identity.ProviderUsername);
        Assert.Null(identity.ProviderAvatarUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void LinkIdentity_WithoutProviderUserId_ThrowsArgumentException(string? providerUserId)
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.LinkIdentity(AuthProviderEnum.GitHub, providerUserId));
        Assert.Empty(user.Identities);
    }

    [Fact]
    public void LinkIdentity_WithTooLongProviderUserId_ThrowsArgumentException()
    {
        User user = UserFactory.Create();
        string providerUserId = new('1', UserIdentity.ProviderUserIdMaxLength + 1);

        Assert.Throws<ArgumentException>(() => user.LinkIdentity(AuthProviderEnum.GitHub, providerUserId));
    }

    [Fact]
    public void LinkIdentity_WithTooLongProviderEmail_ThrowsArgumentException()
    {
        User user = UserFactory.Create();
        string providerEmail = new('a', UserIdentity.ProviderEmailMaxLength + 1);

        Assert.Throws<ArgumentException>(() => user.LinkIdentity(AuthProviderEnum.GitHub, "12345", providerEmail));
    }

    [Fact]
    public void LinkIdentity_WithTooLongProviderUsername_ThrowsArgumentException()
    {
        User user = UserFactory.Create();
        string providerUsername = new('a', UserIdentity.ProviderUsernameMaxLength + 1);

        Assert.Throws<ArgumentException>(
            () => user.LinkIdentity(AuthProviderEnum.GitHub, "12345", providerUsername: providerUsername));
    }

    [Fact]
    public void UpdateProviderProfile_ReplacesProfileSnapshot()
    {
        UserIdentity identity = UserFactory.Create()
            .LinkIdentity(AuthProviderEnum.GitHub, "12345", "old@example.com", "old-login", "https://old.png");

        identity.UpdateProviderProfile("new@example.com", "new-login", null);

        Assert.Equal("new@example.com", identity.ProviderEmail);
        Assert.Equal("new-login", identity.ProviderUsername);
        Assert.Null(identity.ProviderAvatarUrl);
    }

    [Fact]
    public void UpdateProviderProfile_WithInvalidValue_KeepsPreviousSnapshot()
    {
        UserIdentity identity = UserFactory.Create()
            .LinkIdentity(AuthProviderEnum.GitHub, "12345", "old@example.com", "old-login");

        Assert.Throws<ArgumentException>(
            () => identity.UpdateProviderProfile(new string('a', UserIdentity.ProviderEmailMaxLength + 1), "new-login", null));

        Assert.Equal("old@example.com", identity.ProviderEmail);
        Assert.Equal("old-login", identity.ProviderUsername);
    }

    [Fact]
    public void RegisterLogin_RecordsLoginTime()
    {
        UserIdentity identity = UserFactory.Create().LinkIdentity(AuthProviderEnum.GitHub, "12345");
        DateTime before = DateTime.UtcNow;

        identity.RegisterLogin();

        Assert.NotNull(identity.LastLoginAt);
        Assert.InRange(identity.LastLoginAt.Value, before, DateTime.UtcNow);
    }
}

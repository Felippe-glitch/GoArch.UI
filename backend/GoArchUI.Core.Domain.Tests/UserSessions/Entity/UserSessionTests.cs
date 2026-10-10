using System.Net;

using GoArchUI.Core.Domain.Tests.Users;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.UserSessions.Entity;

namespace GoArchUI.Core.Domain.Tests.UserSessions.Entity;

public class UserSessionTests
{
    [Fact]
    public void StartSession_CreatesActiveSession()
    {
        User user = UserFactory.Create();
        IPAddress ipAddress = IPAddress.Parse("203.0.113.7");
        DateTime now = DateTime.UtcNow;
        DateTime expiresAt = now.AddDays(7);

        UserSession session = user.StartSession("token-hash", expiresAt, now, ipAddress, "Firefox/131.0");

        Assert.Equal(7, session.Id.Version);
        Assert.Equal(user.Id, session.UserId);
        Assert.Equal("token-hash", session.RefreshTokenHash);
        Assert.Equal(ipAddress, session.IpAddress);
        Assert.Equal("Firefox/131.0", session.UserAgent);
        Assert.Equal(now, session.CreatedAt);
        Assert.Equal(expiresAt, session.ExpiresAt);
        Assert.Null(session.RevokedAt);
        Assert.False(session.IsRevoked);
        Assert.True(session.IsActive(now));
        Assert.Same(session, Assert.Single(user.Sessions));
    }

    [Fact]
    public void StartSession_FollowsTheCallerClockNotTheMachineClock()
    {
        // Where a fake clock starts by default: years behind the machine clock.
        DateTime now = new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        UserSession session = UserFactory.Create().StartSession("token-hash", now.AddDays(7), now);

        Assert.Equal(now, session.CreatedAt);
        Assert.True(session.IsActive(now));
    }

    [Fact]
    public void StartSession_WithArgumentsSwapped_ThrowsArgumentException()
    {
        // Two DateTime parameters side by side: a swap would put the expiration before the creation.
        DateTime now = DateTime.UtcNow;

        Assert.Throws<ArgumentException>(() => UserFactory.Create().StartSession("token-hash", now, now.AddDays(7)));
    }

    [Fact]
    public void StartSession_WithoutClientInfo_LeavesItEmpty()
    {
        UserSession session = UserFactory.Create().StartSession("token-hash", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);

        Assert.Null(session.IpAddress);
        Assert.Null(session.UserAgent);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void StartSession_WithoutTokenHash_ThrowsArgumentException(string? tokenHash)
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.StartSession(tokenHash, DateTime.UtcNow.AddDays(7), DateTime.UtcNow));
        Assert.Empty(user.Sessions);
    }

    [Fact]
    public void StartSession_WithTooLongTokenHash_ThrowsArgumentException()
    {
        User user = UserFactory.Create();
        string tokenHash = new('h', UserSession.RefreshTokenHashMaxLength + 1);

        Assert.Throws<ArgumentException>(() => user.StartSession(tokenHash, DateTime.UtcNow.AddDays(7), DateTime.UtcNow));
    }

    [Fact]
    public void StartSession_WithExpirationInThePast_ThrowsArgumentException()
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.StartSession("token-hash", DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow));
        Assert.Empty(user.Sessions);
    }

    [Fact]
    public void IsActive_ReturnsFalseFromExpirationOnwards()
    {
        UserSession session = UserFactory.Create().StartSession("token-hash", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);

        Assert.True(session.IsActive(session.ExpiresAt.AddTicks(-1)));
        Assert.False(session.IsActive(session.ExpiresAt));
    }

    [Fact]
    public void Revoke_DeactivatesSession()
    {
        UserSession session = UserFactory.Create().StartSession("token-hash", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        DateTime before = DateTime.UtcNow;

        session.Revoke();

        Assert.True(session.IsRevoked);
        Assert.NotNull(session.RevokedAt);
        Assert.InRange(session.RevokedAt.Value, before, DateTime.UtcNow);
        Assert.False(session.IsActive(DateTime.UtcNow));
    }

    [Fact]
    public void Revoke_WhenAlreadyRevoked_KeepsOriginalRevocationDate()
    {
        UserSession session = UserFactory.Create().StartSession("token-hash", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        session.Revoke();
        DateTime? revokedAt = session.RevokedAt;

        session.Revoke();

        Assert.Equal(revokedAt, session.RevokedAt);
    }
}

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
        DateTime expiresAt = DateTime.UtcNow.AddDays(7);
        DateTime before = DateTime.UtcNow;

        UserSession session = user.StartSession("token-hash", expiresAt, ipAddress, "Firefox/131.0");

        Assert.Equal(7, session.Id.Version);
        Assert.Equal(user.Id, session.UserId);
        Assert.Equal("token-hash", session.RefreshTokenHash);
        Assert.Equal(ipAddress, session.IpAddress);
        Assert.Equal("Firefox/131.0", session.UserAgent);
        Assert.InRange(session.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal(expiresAt, session.ExpiresAt);
        Assert.Null(session.RevokedAt);
        Assert.False(session.IsRevoked);
        Assert.True(session.IsActive(DateTime.UtcNow));
        Assert.Same(session, Assert.Single(user.Sessions));
    }

    [Fact]
    public void StartSession_WithoutClientInfo_LeavesItEmpty()
    {
        UserSession session = UserFactory.Create().StartSession("token-hash", DateTime.UtcNow.AddDays(7));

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

        Assert.Throws<ArgumentException>(() => user.StartSession(tokenHash, DateTime.UtcNow.AddDays(7)));
        Assert.Empty(user.Sessions);
    }

    [Fact]
    public void StartSession_WithTooLongTokenHash_ThrowsArgumentException()
    {
        User user = UserFactory.Create();
        string tokenHash = new('h', UserSession.RefreshTokenHashMaxLength + 1);

        Assert.Throws<ArgumentException>(() => user.StartSession(tokenHash, DateTime.UtcNow.AddDays(7)));
    }

    [Fact]
    public void StartSession_WithExpirationInThePast_ThrowsArgumentException()
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.StartSession("token-hash", DateTime.UtcNow.AddMinutes(-1)));
        Assert.Empty(user.Sessions);
    }

    [Fact]
    public void IsActive_ReturnsFalseFromExpirationOnwards()
    {
        UserSession session = UserFactory.Create().StartSession("token-hash", DateTime.UtcNow.AddDays(7));

        Assert.True(session.IsActive(session.ExpiresAt.AddTicks(-1)));
        Assert.False(session.IsActive(session.ExpiresAt));
    }

    [Fact]
    public void Revoke_DeactivatesSession()
    {
        UserSession session = UserFactory.Create().StartSession("token-hash", DateTime.UtcNow.AddDays(7));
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
        UserSession session = UserFactory.Create().StartSession("token-hash", DateTime.UtcNow.AddDays(7));
        session.Revoke();
        DateTime? revokedAt = session.RevokedAt;

        session.Revoke();

        Assert.Equal(revokedAt, session.RevokedAt);
    }
}

using System.Net;

using GoArchUI.Core.Domain.Tests.Users;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.UserSessions.Entity;
using GoArchUI.Core.Domain.UserSessions.Enums;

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
        Assert.Null(session.RevocationReason);
        Assert.False(session.IsRevoked);
        Assert.True(session.IsActive(now));
        Assert.Same(session, Assert.Single(user.Sessions));
    }

    [Fact]
    public void StartSession_StartsItsOwnFamily()
    {
        DateTime now = DateTime.UtcNow;

        UserSession session = UserFactory.Create().StartSession("token-hash", now.AddDays(7), now, absoluteExpiresAt: now.AddDays(30));

        Assert.Equal(session.Id, session.FamilyId);
        Assert.Equal(now.AddDays(30), session.AbsoluteExpiresAt);
        Assert.Equal(now.AddDays(7), session.ExpiresAt);
    }

    [Fact]
    public void StartSession_WithoutAbsoluteExpiration_EndsTheFamilyAtTheSessionExpiration()
    {
        DateTime now = DateTime.UtcNow;

        UserSession session = UserFactory.Create().StartSession("token-hash", now.AddDays(7), now);

        Assert.Equal(session.ExpiresAt, session.AbsoluteExpiresAt);
    }

    [Fact]
    public void StartSession_NeverOutlivesTheAbsoluteExpiration()
    {
        DateTime now = DateTime.UtcNow;

        UserSession session = UserFactory.Create().StartSession("token-hash", now.AddDays(7), now, absoluteExpiresAt: now.AddDays(1));

        Assert.Equal(now.AddDays(1), session.ExpiresAt);
    }

    [Fact]
    public void RotateSession_RevokesTheCurrentOneAsRotatedAndKeepsItsFamily()
    {
        User user = UserFactory.Create();
        DateTime loginAt = DateTime.UtcNow;
        UserSession current = user.StartSession("hash-1", loginAt.AddDays(7), loginAt, absoluteExpiresAt: loginAt.AddDays(30));
        DateTime now = loginAt.AddDays(2);
        IPAddress ipAddress = IPAddress.Parse("198.51.100.4");

        UserSession next = user.RotateSession(current, "hash-2", now.AddDays(7), now, ipAddress, "Chrome/130.0");

        Assert.True(current.IsRevoked);
        Assert.True(current.WasRotated);
        Assert.Equal(now, current.RevokedAt);
        Assert.NotEqual(current.Id, next.Id);
        Assert.Equal(current.FamilyId, next.FamilyId);
        Assert.Equal(current.AbsoluteExpiresAt, next.AbsoluteExpiresAt);
        Assert.Equal(now.AddDays(7), next.ExpiresAt);
        Assert.Equal(ipAddress, next.IpAddress);
        Assert.Equal("hash-2", next.RefreshTokenHash);
        Assert.True(next.IsActive(now));
        Assert.Equal(2, user.Sessions.Count);
    }

    [Fact]
    public void RotateSession_NeverExtendsPastTheAbsoluteExpiration()
    {
        // Refreshing every few days forever must still end at the login's ceiling.
        User user = UserFactory.Create();
        DateTime loginAt = DateTime.UtcNow;
        UserSession session = user.StartSession("hash-0", loginAt.AddDays(7), loginAt, absoluteExpiresAt: loginAt.AddDays(30));

        for (int day = 6; day <= 29; day += 6)
        {
            DateTime now = loginAt.AddDays(day);
            session = user.RotateSession(session, $"hash-{day}", now.AddDays(7), now);
        }

        Assert.Equal(loginAt.AddDays(30), session.ExpiresAt);
        Assert.False(session.IsActive(loginAt.AddDays(30)));
    }

    [Fact]
    public void RotateSession_OfARevokedSession_ThrowsInvalidOperationException()
    {
        User user = UserFactory.Create();
        DateTime now = DateTime.UtcNow;
        UserSession current = user.StartSession("hash-1", now.AddDays(7), now);
        current.Revoke(SessionRevocationReasonEnum.Logout, now);

        Assert.Throws<InvalidOperationException>(() => user.RotateSession(current, "hash-2", now.AddDays(7), now));
        Assert.Single(user.Sessions);
    }

    [Fact]
    public void RotateSession_OfAnotherUsersSession_ThrowsArgumentException()
    {
        DateTime now = DateTime.UtcNow;
        UserSession someoneElses = UserFactory.Create().StartSession("hash-1", now.AddDays(7), now);
        User user = UserFactory.Create(username: "bob", email: "bob@example.com");

        Assert.Throws<ArgumentException>(() => user.RotateSession(someoneElses, "hash-2", now.AddDays(7), now));
        Assert.False(someoneElses.IsRevoked);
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
    public void Revoke_DeactivatesSessionAndRecordsWhenAndWhy()
    {
        DateTime now = DateTime.UtcNow;
        UserSession session = UserFactory.Create().StartSession("token-hash", now.AddDays(7), now);

        session.Revoke(SessionRevocationReasonEnum.Logout, now);

        Assert.True(session.IsRevoked);
        Assert.Equal(now, session.RevokedAt);
        Assert.Equal(SessionRevocationReasonEnum.Logout, session.RevocationReason);
        Assert.False(session.WasRotated);
        Assert.False(session.IsActive(now));
    }

    [Fact]
    public void Revoke_WhenAlreadyRevoked_KeepsOriginalDateAndReason()
    {
        DateTime now = DateTime.UtcNow;
        UserSession session = UserFactory.Create().StartSession("token-hash", now.AddDays(7), now);
        session.Revoke(SessionRevocationReasonEnum.Rotated, now);

        session.Revoke(SessionRevocationReasonEnum.TokenReuse, now.AddMinutes(5));

        Assert.Equal(now, session.RevokedAt);
        Assert.Equal(SessionRevocationReasonEnum.Rotated, session.RevocationReason);
    }
}

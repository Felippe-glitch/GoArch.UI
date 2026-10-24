using GoArchUI.Core.Domain.Tests.Users;
using GoArchUI.Core.Domain.TrustedDevices.Entity;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.Domain.Tests.TrustedDevices.Entity;

public class TrustedDeviceTests
{
    [Fact]
    public void TrustDevice_CreatesDeviceWithoutFailures()
    {
        User user = UserFactory.Create();
        DateTime now = DateTime.UtcNow;

        TrustedDevice device = user.TrustDevice("device-hash", now.AddDays(180), now);

        Assert.Equal(7, device.Id.Version);
        Assert.Equal(user.Id, device.UserId);
        Assert.Equal("device-hash", device.TokenHash);
        Assert.Equal(now, device.CreatedAt);
        Assert.Equal(now.AddDays(180), device.ExpiresAt);
        Assert.Null(device.LastUsedAt);
        Assert.Equal(0, device.FailedLoginCount);
        Assert.False(device.IsLockedOut(now));
        Assert.False(device.IsExpired(now));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TrustDevice_WithoutTokenHash_ThrowsArgumentException(string? tokenHash)
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.TrustDevice(tokenHash!, DateTime.UtcNow.AddDays(180), DateTime.UtcNow));
        Assert.Empty(user.TrustedDevices);
    }

    [Fact]
    public void TrustDevice_WithTooLongTokenHash_ThrowsArgumentException()
    {
        string tokenHash = new('h', TrustedDevice.TokenHashMaxLength + 1);

        Assert.Throws<ArgumentException>(() => UserFactory.Create().TrustDevice(tokenHash, DateTime.UtcNow.AddDays(180), DateTime.UtcNow));
    }

    [Fact]
    public void TrustDevice_WithExpirationInThePast_ThrowsArgumentException()
    {
        DateTime now = DateTime.UtcNow;

        Assert.Throws<ArgumentException>(() => UserFactory.Create().TrustDevice("device-hash", now, now.AddDays(180)));
    }

    [Fact]
    public void IsLockedOut_EndsExactlyAtLockoutEnd()
    {
        DateTime now = DateTime.UtcNow;
        DateTime lockoutEnd = now.AddMinutes(15);
        TrustedDevice device = UserFactory.Create().TrustDevice("device-hash", now.AddDays(180), now).WithLoginFailures(0, lockoutEnd);

        Assert.True(device.IsLockedOut(lockoutEnd.AddTicks(-1)));
        Assert.False(device.IsLockedOut(lockoutEnd));
    }

    [Fact]
    public void RegisterLogin_ClearsFailuresAndLockout()
    {
        DateTime now = DateTime.UtcNow;
        User user = UserFactory.Create();
        TrustedDevice device = user.TrustDevice("device-hash", now.AddDays(180), now).WithLoginFailures(3, now.AddMinutes(15));

        user.RegisterLogin(device, now);

        Assert.Equal(0, device.FailedLoginCount);
        Assert.Null(device.LastFailedLoginAt);
        Assert.Null(device.LockoutEnd);
        Assert.Equal(now, device.LastUsedAt);
    }
}

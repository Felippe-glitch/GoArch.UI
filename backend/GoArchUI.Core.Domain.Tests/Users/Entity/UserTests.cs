using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.UserIdentities.Entity;
using GoArchUI.Core.Domain.UserIdentities.Enums;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.TrustedDevices.Entity;
using GoArchUI.Core.Domain.UserSessions.Entity;
using GoArchUI.Core.Domain.UserSessions.Enums;

namespace GoArchUI.Core.Domain.Tests.Users.Entity;

public class UserTests
{
    [Fact]
    public void Constructor_CreatesActiveUserWithDefaultSettings()
    {
        DateTime before = DateTime.UtcNow;

        User user = new("alice", "Alice Silva", "alice@example.com", "hash", UserRoleEnum.Admin);

        Assert.Equal(7, user.Id.Version);
        Assert.Equal("alice", user.Username);
        Assert.Equal("Alice Silva", user.DisplayName);
        Assert.Equal("alice@example.com", user.Email);
        Assert.Equal("hash", user.PasswordHash);
        Assert.False(user.EmailVerified);
        Assert.Equal(UserRoleEnum.Admin, user.Role);
        Assert.Equal(UserStatusEnum.Active, user.Status);
        Assert.True(user.IsActive);
        Assert.InRange(user.CreatedAt, before, DateTime.UtcNow);
        Assert.Equal(user.CreatedAt, user.UpdatedAt);
        Assert.Null(user.LastLoginAt);
        Assert.Null(user.DeletedAt);
        Assert.Null(user.AvatarUrl);
        Assert.Null(user.Bio);
        Assert.Null(user.WebsiteUrl);
        Assert.Null(user.GithubUrl);
        Assert.Null(user.LinkedinUrl);
        Assert.Equal(user.Id, user.Settings.UserId);
        Assert.Empty(user.Identities);
        Assert.Empty(user.Sessions);
        Assert.Empty(user.EmailVerificationTokens);
        Assert.Empty(user.PasswordResetTokens);
    }

    [Fact]
    public void Constructor_WithoutPasswordHash_CreatesAccountForExternalLoginOnly()
    {
        User user = UserFactory.Create(passwordHash: null);

        Assert.Null(user.PasswordHash);
    }

    [Theory]
    [InlineData("alice", "alice")]
    [InlineData("  Alice_01  ", "alice_01")]
    [InlineData("john-doe", "john-doe")]
    public void SetUsername_StoresNormalizedUsername(string username, string expected)
    {
        User user = UserFactory.Create();

        user.SetUsername(username);

        Assert.Equal(expected, user.Username);
    }

    [Fact]
    public void SetUsername_AcceptsMaximumLength()
    {
        User user = UserFactory.Create();
        string username = new('a', User.UsernameMaxLength);

        user.SetUsername(username);

        Assert.Equal(username, user.Username);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetUsername_WhenEmpty_ThrowsArgumentException(string? username)
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.SetUsername(username));
    }

    [Fact]
    public void SetUsername_WhenTooLong_ThrowsArgumentException()
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.SetUsername(new string('a', User.UsernameMaxLength + 1)));
    }

    [Theory]
    [InlineData("alice@example.com")] // '@' is reserved: login tells e-mail and username apart by it
    [InlineData("-alice")]
    [InlineData("alice_")]
    [InlineData("ali--ce")]
    [InlineData("ali ce")]
    [InlineData("joão")]
    public void SetUsername_WithInvalidCharacters_ThrowsBusinessRuleException(string username)
    {
        User user = UserFactory.Create();

        Assert.Throws<BusinessRuleException>(() => user.SetUsername(username));
        Assert.Equal("alice", user.Username);
    }

    [Theory]
    [InlineData("Octocat", "octocat")]
    [InlineData("joao-silva", "joao-silva")]
    [InlineData("joao.silva", "joao_silva")]
    [InlineData("maria..souza", "maria_souza")]
    [InlineData("ali--ce", "ali_ce")]
    [InlineData("user+tag", "user_tag")]
    [InlineData("-john_", "john")]
    [InlineData("João Conceição", "joao_conceicao")]
    public void ToUsernameCandidate_ProducesUsernameAcceptedBySetUsername(string seed, string expected)
    {
        string candidate = User.ToUsernameCandidate(seed);
        User user = UserFactory.Create();

        user.SetUsername(candidate);

        Assert.Equal(expected, candidate);
        Assert.Equal(expected, user.Username);
    }

    [Theory]
    [InlineData("")]
    [InlineData("...")]
    [InlineData("日本語")]
    public void ToUsernameCandidate_WhenNothingUsableIsLeft_ReturnsNull(string seed)
    {
        Assert.Null(User.ToUsernameCandidate(seed));
    }

    [Fact]
    public void ToUsernameCandidate_LeavesRoomForSuffix()
    {
        string candidate = User.ToUsernameCandidate(new string('a', 60), reservedLength: 4);

        Assert.Equal(User.UsernameMaxLength - 4, candidate.Length);
        UserFactory.Create().SetUsername(candidate + "1234");
    }

    [Fact]
    public void ToUsernameCandidate_WhenTruncationEndsOnSeparator_TrimsIt()
    {
        // "aaa…a_b" cut at 46 characters would end with "_".
        string candidate = User.ToUsernameCandidate(new string('a', 45) + ".b", reservedLength: 4);

        Assert.Equal(new string('a', 45), candidate);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(User.UsernameMaxLength)]
    public void ToUsernameCandidate_WithInvalidReservedLength_ThrowsArgumentOutOfRangeException(int reservedLength)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => User.ToUsernameCandidate("alice", reservedLength));
    }

    [Theory]
    [InlineData("Ana", "Ana")]
    [InlineData("  José da Silva  ", "José da Silva")]
    [InlineData("O'Brien", "O'Brien")]
    [InlineData("Jean-Luc Picard", "Jean-Luc Picard")]
    [InlineData("J. R. R. Tolkien", "J. R. R. Tolkien")]
    [InlineData("Dr.", "Dr.")]
    public void SetDisplayName_StoresTrimmedName(string displayName, string expected)
    {
        User user = UserFactory.Create();

        user.SetDisplayName(displayName);

        Assert.Equal(expected, user.DisplayName);
    }

    [Fact]
    public void SetDisplayName_AcceptsMaximumLength()
    {
        User user = UserFactory.Create();
        string displayName = new('a', User.DisplayNameMaxLength);

        user.SetDisplayName(displayName);

        Assert.Equal(displayName, user.DisplayName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetDisplayName_WhenEmpty_ThrowsArgumentException(string? displayName)
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.SetDisplayName(displayName));
    }

    [Fact]
    public void SetDisplayName_WhenTooLong_ThrowsArgumentException()
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.SetDisplayName(new string('a', User.DisplayNameMaxLength + 1)));
    }

    [Theory]
    [InlineData("Ana  Maria")]
    [InlineData("Ana!")]
    [InlineData("-Ana")]
    [InlineData("Ana-")]
    [InlineData("Ana..Maria")]
    public void SetDisplayName_WithInvalidFormat_ThrowsBusinessRuleException(string displayName)
    {
        User user = UserFactory.Create();

        Assert.Throws<BusinessRuleException>(() => user.SetDisplayName(displayName));
        Assert.Equal("Alice Silva", user.DisplayName);
    }

    [Fact]
    public void SetEmail_StoresNormalizedEmail()
    {
        User user = UserFactory.Create();

        user.SetEmail("  Alice.Souza@Example.COM ");

        Assert.Equal("alice.souza@example.com", user.Email);
    }

    [Fact]
    public void SetEmail_AcceptsMaximumLength()
    {
        User user = UserFactory.Create();
        string email = new string('a', User.EmailMaxLength - "@example.com".Length) + "@example.com";

        user.SetEmail(email);

        Assert.Equal(email, user.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetEmail_WhenEmpty_ThrowsArgumentException(string? email)
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.SetEmail(email));
    }

    [Fact]
    public void SetEmail_WhenTooLong_ThrowsArgumentException()
    {
        User user = UserFactory.Create();
        string email = new string('a', User.EmailMaxLength + 1 - "@example.com".Length) + "@example.com";

        Assert.Throws<ArgumentException>(() => user.SetEmail(email));
    }

    [Theory]
    [InlineData("alice")]
    [InlineData("alice@")]
    [InlineData("@example.com")]
    [InlineData("alice@example")]
    [InlineData("ali ce@example.com")]
    [InlineData("alice@@example.com")]
    public void SetEmail_WithInvalidFormat_ThrowsBusinessRuleException(string email)
    {
        User user = UserFactory.Create();

        Assert.Throws<BusinessRuleException>(() => user.SetEmail(email));
        Assert.Equal("alice@example.com", user.Email);
    }

    [Fact]
    public void SetEmail_WithDifferentAddress_ResetsVerification()
    {
        User user = UserFactory.Create();
        user.VerifyEmail();

        user.SetEmail("alice.new@example.com");

        Assert.False(user.EmailVerified);
    }

    [Fact]
    public void SetEmail_WithSameAddress_KeepsVerification()
    {
        User user = UserFactory.Create(email: "alice@example.com");
        user.VerifyEmail();

        user.SetEmail("  ALICE@example.com ");

        Assert.True(user.EmailVerified);
    }

    [Fact]
    public void SetPasswordHash_StoresHash()
    {
        User user = UserFactory.Create();

        user.SetPasswordHash("hashed:new");

        Assert.Equal("hashed:new", user.PasswordHash);
    }

    [Fact]
    public void SetPasswordHash_AcceptsMaximumLength()
    {
        User user = UserFactory.Create();
        string hash = new('h', User.PasswordHashMaxLength);

        user.SetPasswordHash(hash);

        Assert.Equal(hash, user.PasswordHash);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SetPasswordHash_WhenEmpty_ThrowsArgumentException(string? hash)
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.SetPasswordHash(hash));
        Assert.Equal(UserFactory.PasswordHash, user.PasswordHash);
    }

    [Fact]
    public void SetPasswordHash_WhenTooLong_ThrowsArgumentException()
    {
        User user = UserFactory.Create();

        Assert.Throws<ArgumentException>(() => user.SetPasswordHash(new string('h', User.PasswordHashMaxLength + 1)));
    }

    [Fact]
    public void UpdateProfile_StoresTrimmedValues()
    {
        User user = UserFactory.Create();
        DateTime before = DateTime.UtcNow;

        user.UpdateProfile(
            " Alice Souza ",
            " https://cdn.example/alice.png ",
            " Backend dev ",
            " https://alice.dev ",
            " https://github.com/alice ",
            " https://linkedin.com/in/alice ");

        Assert.Equal("Alice Souza", user.DisplayName);
        Assert.Equal("https://cdn.example/alice.png", user.AvatarUrl);
        Assert.Equal("Backend dev", user.Bio);
        Assert.Equal("https://alice.dev", user.WebsiteUrl);
        Assert.Equal("https://github.com/alice", user.GithubUrl);
        Assert.Equal("https://linkedin.com/in/alice", user.LinkedinUrl);
        Assert.InRange(user.UpdatedAt, before, DateTime.UtcNow);
    }

    [Fact]
    public void UpdateProfile_WithBlankOptionalValues_ClearsThem()
    {
        User user = UserFactory.Create();
        user.UpdateProfile("Alice Silva", "a", "b", "c", "d", "e");

        user.UpdateProfile("Alice Silva", null, "", "   ", null, "");

        Assert.Null(user.AvatarUrl);
        Assert.Null(user.Bio);
        Assert.Null(user.WebsiteUrl);
        Assert.Null(user.GithubUrl);
        Assert.Null(user.LinkedinUrl);
    }

    [Fact]
    public void UpdateProfile_WithInvalidDisplayName_ThrowsAndKeepsProfile()
    {
        User user = UserFactory.Create();

        Assert.Throws<BusinessRuleException>(() => user.UpdateProfile("Ana!", "a", "b", "c", "d", "e"));

        Assert.Equal("Alice Silva", user.DisplayName);
        Assert.Null(user.AvatarUrl);
        Assert.Null(user.Bio);
    }

    [Fact]
    public void SetRole_ChangesRole()
    {
        User user = UserFactory.Create();
        DateTime before = DateTime.UtcNow;

        user.SetRole(UserRoleEnum.Admin);

        Assert.Equal(UserRoleEnum.Admin, user.Role);
        Assert.InRange(user.UpdatedAt, before, DateTime.UtcNow);
    }

    [Fact]
    public void VerifyEmail_MarksEmailAsVerified()
    {
        User user = UserFactory.Create();

        user.VerifyEmail();

        Assert.True(user.EmailVerified);
    }

    [Fact]
    public void VerifyEmail_WhenAlreadyVerified_DoesNotTouchUser()
    {
        User user = UserFactory.Create();
        user.VerifyEmail();
        DateTime updatedAt = user.UpdatedAt;

        user.VerifyEmail();

        Assert.True(user.EmailVerified);
        Assert.Equal(updatedAt, user.UpdatedAt);
    }

    [Fact]
    public void Suspend_ChangesStatusToSuspended()
    {
        User user = UserFactory.Create();

        user.Suspend();

        Assert.Equal(UserStatusEnum.Suspended, user.Status);
        Assert.False(user.IsActive);
    }

    [Fact]
    public void Deactivate_ChangesStatusToInactive()
    {
        User user = UserFactory.Create();

        user.Deactivate();

        Assert.Equal(UserStatusEnum.Inactive, user.Status);
        Assert.False(user.IsActive);
    }

    [Fact]
    public void Activate_ReactivatesSuspendedUser()
    {
        User user = UserFactory.Create();
        user.Suspend();

        user.Activate();

        Assert.Equal(UserStatusEnum.Active, user.Status);
        Assert.True(user.IsActive);
    }

    [Fact]
    public void Activate_WhenAlreadyActive_DoesNotTouchUser()
    {
        User user = UserFactory.Create();
        DateTime updatedAt = user.UpdatedAt;

        user.Activate();

        Assert.Equal(UserStatusEnum.Active, user.Status);
        Assert.Equal(updatedAt, user.UpdatedAt);
    }

    [Fact]
    public void Delete_SoftDeletesUser()
    {
        User user = UserFactory.Create();
        DateTime before = DateTime.UtcNow;

        user.Delete();

        Assert.Equal(UserStatusEnum.Deleted, user.Status);
        Assert.False(user.IsActive);
        Assert.NotNull(user.DeletedAt);
        Assert.InRange(user.DeletedAt.Value, before, DateTime.UtcNow);
    }

    [Fact]
    public void Delete_WhenAlreadyDeleted_KeepsOriginalDeletionDate()
    {
        User user = UserFactory.Create();
        user.Delete();
        DateTime? deletedAt = user.DeletedAt;

        user.Delete();

        Assert.Equal(deletedAt, user.DeletedAt);
    }

    [Theory]
    [InlineData(UserStatusEnum.Active)]
    [InlineData(UserStatusEnum.Suspended)]
    [InlineData(UserStatusEnum.Inactive)]
    public void StatusChange_OnDeletedUser_ThrowsBusinessRuleException(UserStatusEnum target)
    {
        User user = UserFactory.Create();
        user.Delete();
        Action change = target switch
        {
            UserStatusEnum.Active => user.Activate,
            UserStatusEnum.Suspended => user.Suspend,
            _ => user.Deactivate,
        };

        BusinessRuleException exception = Assert.Throws<BusinessRuleException>(change);

        Assert.Equal("A deleted user cannot change status.", exception.Message);
        Assert.Equal(UserStatusEnum.Deleted, user.Status);
    }

    [Fact]
    public void RegisterLogin_RecordsLoginTime()
    {
        User user = UserFactory.Create();
        DateTime before = DateTime.UtcNow;

        user.RegisterLogin();

        Assert.NotNull(user.LastLoginAt);
        Assert.InRange(user.LastLoginAt.Value, before, DateTime.UtcNow);
    }

    [Fact]
    public void NewUser_HasNoFailedLoginsAndIsNotLockedOut()
    {
        User user = UserFactory.Create();

        Assert.Equal(0, user.FailedLoginCount);
        Assert.Null(user.LockoutEnd);
        Assert.False(user.IsLockedOut(DateTime.UtcNow));
    }

    [Fact]
    public void IsLockedOut_EndsExactlyAtLockoutEnd()
    {
        DateTime lockoutEnd = new(2026, 10, 4, 12, 15, 0, DateTimeKind.Utc);
        User user = UserFactory.Create().WithLoginFailures(0, lockoutEnd);

        Assert.True(user.IsLockedOut(lockoutEnd - TimeSpan.FromTicks(1)));
        Assert.False(user.IsLockedOut(lockoutEnd));
    }

    [Fact]
    public void RegisterLogin_ResetsFailedLoginsAndLockout()
    {
        DateTime now = DateTime.UtcNow;
        User user = UserFactory.Create().WithLoginFailures(3, now.AddMinutes(15));

        user.RegisterLogin();

        Assert.Equal(0, user.FailedLoginCount);
        Assert.Null(user.LockoutEnd);
        Assert.False(user.IsLockedOut(now));
    }

    [Fact]
    public void RevokeAllSessions_RevokesEverySession()
    {
        User user = UserFactory.Create();
        DateTime expiresAt = DateTime.UtcNow.AddDays(7);
        user.StartSession("hash-1", expiresAt, DateTime.UtcNow);
        user.StartSession("hash-2", expiresAt, DateTime.UtcNow);
        user.StartSession("hash-3", expiresAt, DateTime.UtcNow);

        user.RevokeAllSessions(SessionRevocationReasonEnum.LogoutEverywhere, DateTime.UtcNow);

        Assert.Equal(3, user.Sessions.Count);
        Assert.All(user.Sessions, session => Assert.Equal(SessionRevocationReasonEnum.LogoutEverywhere, session.RevocationReason));
    }

    [Fact]
    public void RevokeAllSessions_SparesTheExceptedFamily()
    {
        User user = UserFactory.Create();
        DateTime now = DateTime.UtcNow;
        UserSession mine = user.StartSession("hash-1", now.AddDays(7), now);
        UserSession other = user.StartSession("hash-2", now.AddDays(7), now);

        user.RevokeAllSessions(SessionRevocationReasonEnum.PasswordChanged, now, exceptFamilyId: mine.FamilyId);

        Assert.False(mine.IsRevoked);
        Assert.Equal(SessionRevocationReasonEnum.PasswordChanged, other.RevocationReason);
    }

    [Fact]
    public void RevokeAllSessions_KeepsOriginalRevocationTimeOfAlreadyRevokedSessions()
    {
        User user = UserFactory.Create();
        UserSession revoked = user.StartSession("hash-1", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        revoked.Revoke(SessionRevocationReasonEnum.Rotated, DateTime.UtcNow);
        DateTime? revokedAt = revoked.RevokedAt;

        user.RevokeAllSessions(SessionRevocationReasonEnum.TokenReuse, DateTime.UtcNow.AddMinutes(1));

        Assert.Equal(revokedAt, revoked.RevokedAt);
        Assert.True(revoked.WasRotated);
    }

    [Fact]
    public void FindSession_ReturnsSessionWithMatchingHash()
    {
        User user = UserFactory.Create();
        DateTime expiresAt = DateTime.UtcNow.AddDays(7);
        user.StartSession("hash-1", expiresAt, DateTime.UtcNow);
        UserSession expected = user.StartSession("hash-2", expiresAt, DateTime.UtcNow);

        Assert.Same(expected, user.FindSession("hash-2"));
    }

    [Fact]
    public void FindSession_WhenHashIsUnknown_ReturnsNull()
    {
        User user = UserFactory.Create();
        user.StartSession("hash-1", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);

        Assert.Null(user.FindSession("unknown-hash"));
    }

    [Fact]
    public void FindSession_ReturnsRevokedSessionToo()
    {
        // Refresh reuse detection depends on finding a session that was already revoked.
        User user = UserFactory.Create();
        UserSession revoked = user.StartSession("hash-1", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        revoked.Revoke(SessionRevocationReasonEnum.Rotated, DateTime.UtcNow);

        Assert.Same(revoked, user.FindSession("hash-1"));
    }

    [Fact]
    public void TrustDevice_AddsADeviceTheUserTrusts()
    {
        User user = UserFactory.Create();
        DateTime now = DateTime.UtcNow;

        TrustedDevice device = user.TrustDevice("device-hash", now.AddDays(180), now);

        Assert.Same(device, Assert.Single(user.TrustedDevices));
        Assert.Same(device, user.FindTrustedDevice("device-hash"));
        Assert.True(user.Trusts(device, now));
    }

    [Fact]
    public void FindTrustedDevice_WithoutHash_ReturnsNull()
    {
        User user = UserFactory.Create();
        user.TrustDevice("device-hash", DateTime.UtcNow.AddDays(180), DateTime.UtcNow);

        Assert.Null(user.FindTrustedDevice(null!));
        Assert.Null(user.FindTrustedDevice("other-hash"));
    }

    [Fact]
    public void Trusts_EndsWhenTheDeviceExpires()
    {
        User user = UserFactory.Create();
        DateTime now = DateTime.UtcNow;
        TrustedDevice device = user.TrustDevice("device-hash", now.AddDays(180), now);

        Assert.True(user.Trusts(device, device.ExpiresAt.AddTicks(-1)));
        Assert.False(user.Trusts(device, device.ExpiresAt));
    }

    [Fact]
    public void Trusts_RejectsAnotherUsersDeviceAndNull()
    {
        DateTime now = DateTime.UtcNow;
        TrustedDevice someoneElses = UserFactory.Create().TrustDevice("device-hash", now.AddDays(180), now);
        User user = UserFactory.Create(username: "bob", email: "bob@example.com");

        Assert.False(user.Trusts(someoneElses, now));
        Assert.False(user.Trusts(null!, now));
    }

    [Fact]
    public void DistrustAllDevices_EndsTrustInEveryDeviceSoFarButNotLaterOnes()
    {
        User user = UserFactory.Create();
        DateTime now = DateTime.UtcNow;
        TrustedDevice before = user.TrustDevice("hash-1", now.AddDays(180), now);

        user.DistrustAllDevices(now.AddMinutes(1));
        TrustedDevice after = user.TrustDevice("hash-2", now.AddDays(180), now.AddMinutes(2));

        Assert.False(user.Trusts(before, now.AddMinutes(3)));
        Assert.True(user.Trusts(after, now.AddMinutes(3)));
    }

    [Fact]
    public void RegisterLogin_FromTrustedDevice_ClearsTheDeviceFailuresButNotTheAccountLockout()
    {
        DateTime now = DateTime.UtcNow;
        DateTime lockoutEnd = now.AddMinutes(15);
        User user = UserFactory.Create().WithLoginFailures(3, lockoutEnd);
        TrustedDevice device = user.TrustDevice("device-hash", now.AddDays(180), now);

        user.RegisterLogin(device, now);

        Assert.Equal(now, user.LastLoginAt);
        Assert.Equal(now, device.LastUsedAt);
        Assert.Equal(0, device.FailedLoginCount);
        // Whoever locked the account for strangers is still out there.
        Assert.Equal(3, user.FailedLoginCount);
        Assert.Equal(lockoutEnd, user.LockoutEnd);
    }

    [Fact]
    public void RegisterLogin_FromAnotherUsersDevice_ThrowsArgumentException()
    {
        DateTime now = DateTime.UtcNow;
        TrustedDevice someoneElses = UserFactory.Create().TrustDevice("device-hash", now.AddDays(180), now);
        User user = UserFactory.Create(username: "bob", email: "bob@example.com");

        Assert.Throws<ArgumentException>(() => user.RegisterLogin(someoneElses, now));
        Assert.Null(user.LastLoginAt);
    }

    [Fact]
    public void LinkIdentity_AddsIdentityToUser()
    {
        User user = UserFactory.Create();
        DateTime before = DateTime.UtcNow;

        UserIdentity identity = user.LinkIdentity(AuthProviderEnum.GitHub, "12345");

        Assert.Same(identity, Assert.Single(user.Identities));
        Assert.InRange(user.UpdatedAt, before, DateTime.UtcNow);
    }

    [Fact]
    public void LinkIdentity_AllowsSameIdOnOtherProviderAndOtherIdOnSameProvider()
    {
        User user = UserFactory.Create();

        user.LinkIdentity(AuthProviderEnum.GitHub, "1");
        user.LinkIdentity(AuthProviderEnum.Google, "1");
        user.LinkIdentity(AuthProviderEnum.GitHub, "2");

        Assert.Equal(3, user.Identities.Count);
    }

    [Fact]
    public void LinkIdentity_WhenAlreadyLinked_ThrowsBusinessRuleException()
    {
        User user = UserFactory.Create();
        user.LinkIdentity(AuthProviderEnum.GitHub, "12345");

        BusinessRuleException exception = Assert.Throws<BusinessRuleException>(
            () => user.LinkIdentity(AuthProviderEnum.GitHub, "12345"));

        Assert.Equal("Identity GitHub/12345 is already linked to this user.", exception.Message);
        Assert.Single(user.Identities);
    }

    [Fact]
    public void FindIdentity_ReturnsTheIdentityOfThatProviderAndId()
    {
        User user = UserFactory.Create();
        user.LinkIdentity(AuthProviderEnum.Google, "12345");
        UserIdentity gitHub = user.LinkIdentity(AuthProviderEnum.GitHub, "12345");

        Assert.Same(gitHub, user.FindIdentity(AuthProviderEnum.GitHub, "12345"));
    }

    [Fact]
    public void FindIdentity_WhenNotLinked_ReturnsNull()
    {
        User user = UserFactory.Create();
        user.LinkIdentity(AuthProviderEnum.GitHub, "12345");

        Assert.Null(user.FindIdentity(AuthProviderEnum.GitHub, "99999"));
        Assert.Null(user.FindIdentity(AuthProviderEnum.Google, "12345"));
    }

    [Theory]
    [InlineData("Alice Silva")]
    [InlineData("  José d'Ávila  ")]
    [InlineData("J. R. R. Tolkien")]
    public void IsValidDisplayName_AcceptsWhatSetDisplayNameAccepts(string displayName)
    {
        Assert.True(User.IsValidDisplayName(displayName));
        UserFactory.Create().SetDisplayName(displayName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("Alice 🚀")]
    [InlineData("Alice (AS)")]
    [InlineData("alice_silva")]
    public void IsValidDisplayName_RejectsWithoutThrowing(string? displayName)
    {
        Assert.False(User.IsValidDisplayName(displayName));
    }

    [Fact]
    public void IsValidDisplayName_RejectsOverMaximumLength()
    {
        Assert.False(User.IsValidDisplayName(new string('a', User.DisplayNameMaxLength + 1)));
    }
}

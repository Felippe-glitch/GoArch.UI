using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.CrossCutting.Security;
using GoArchUI.Core.Domain.UserIdentities.Entity;
using GoArchUI.Core.Domain.UserIdentities.Enums;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.Users.Repository;
using GoArchUI.Core.Domain.Users.Service;
using GoArchUI.Core.Domain.TrustedDevices.Entity;
using GoArchUI.Core.Domain.UserSessions.Entity;
using GoArchUI.Core.Domain.UserSessions.Enums;
using NSubstitute;

namespace GoArchUI.Core.Domain.Tests.Users.Service;

public class UserServiceTests
{
    private static readonly Guid AdminId = Guid.NewGuid();

    private readonly IUserRepository _repository = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _passwordHasher = Substitute.For<IPasswordHasher>();
    private readonly UserService _service;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public UserServiceTests()
    {
        // Nothing exists unless a test says otherwise.
        _repository.GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<User>(null!));
        _repository.GetByUsernameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<User>(null!));
        _repository.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<User>(null!));
        _repository.GetForLoginAsync(Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<User>(null!));
        _repository.GetBySessionTokenHashAsync(Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<User>(null!));
        _repository.GetByEmailVerificationTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<User>(null!));
        _repository.GetWithActiveSessionsAsync(Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<User>(null!));
        _repository.GetByIdentityAsync(Arg.Any<AuthProviderEnum>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<User>(null!));

        // Deterministic stand-in for BCrypt: "hashed:" + password.
        _passwordHasher.Hash(Arg.Any<string>()).Returns(call => $"hashed:{call.ArgAt<string>(0)}");
        _passwordHasher.Verify(Arg.Any<string>(), Arg.Any<string>())
            .Returns(call => call.ArgAt<string>(1) == $"hashed:{call.ArgAt<string>(0)}");

        _service = new UserService(_repository, _passwordHasher);
    }

    private User GivenExistingUser(User? user = null)
    {
        user ??= UserFactory.Create();
        _repository.GetAsync(user.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));
        _repository.GetWithActiveSessionsAsync(user.Id, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));
        return user;
    }

    private static RegisterUserCommand ValidRegistration() => new()
    {
        Username = "alice",
        DisplayName = "Alice Silva",
        Email = "alice@example.com",
        Password = UserFactory.Password,
    };

    [Fact]
    public async Task Register_CreatesUserWithHashedPasswordAndNormalizedData()
    {
        RegisterUserCommand command = ValidRegistration() with
        {
            Username = "  Alice  ",
            Email = " ALICE@Example.com ",
            Role = UserRoleEnum.Admin,
        };

        RegistrationResult result = await _service.Register(command, Ct);
        User user = result.User;

        Assert.True(result.IsNewAccount);
        Assert.False(user.EmailVerified);
        Assert.Equal("alice", user.Username);
        Assert.Equal("Alice Silva", user.DisplayName);
        Assert.Equal("alice@example.com", user.Email);
        Assert.Equal(UserFactory.PasswordHash, user.PasswordHash);
        Assert.Equal(UserRoleEnum.Admin, user.Role);
        await _repository.Received(1).GetByUsernameAsync("alice", Ct);
        await _repository.Received(1).GetByEmailAsync("alice@example.com", Ct);
        await _repository.Received(1).InsertAsync(user, Ct);
    }

    [Fact]
    public async Task Register_WithoutRole_CreatesRegularUser()
    {
        RegistrationResult result = await _service.Register(ValidRegistration(), Ct);

        Assert.Equal(UserRoleEnum.User, result.User.Role);
    }

    [Fact]
    public async Task Register_WhenUsernameIsTaken_ThrowsBusinessRuleException()
    {
        _repository.GetByUsernameAsync("alice", Arg.Any<CancellationToken>()).Returns(Task.FromResult(UserFactory.Create()));

        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.Register(ValidRegistration(), Ct));

        Assert.Equal("A user with this username already exists.", exception.Message);
        await _repository.DidNotReceive().InsertAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        _passwordHasher.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Fact]
    public async Task Register_WhenEmailIsTaken_ReturnsTheOwnerWithoutCreatingAnything()
    {
        User owner = UserFactory.Create(username: "alice-original");
        _repository.GetByEmailAsync("alice@example.com", Arg.Any<CancellationToken>()).Returns(Task.FromResult(owner));

        RegistrationResult result = await _service.Register(ValidRegistration(), Ct);

        Assert.False(result.IsNewAccount);
        Assert.Same(owner, result.User);
        await _repository.DidNotReceive().InsertAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        // Equal timing: BCrypt runs even though nothing will be stored.
        _passwordHasher.Received(1).Hash(UserFactory.Password);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")]
    public async Task Register_WithPasswordShorterThanMinimum_ThrowsBusinessRuleException(string? password)
    {
        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.Register(ValidRegistration() with { Password = password }, Ct));

        Assert.Equal("Password must have at least 8 characters.", exception.Message);
        await _repository.DidNotReceive().InsertAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        _passwordHasher.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Theory]
    [InlineData("a", 73)]
    [InlineData("ç", 37)] // 37 characters, but 74 bytes: two per "ç"
    public async Task Register_WithPasswordOver72Bytes_ThrowsBusinessRuleException(string character, int count)
    {
        string password = string.Concat(Enumerable.Repeat(character, count));

        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.Register(ValidRegistration() with { Password = password }, Ct));

        Assert.Equal("Password cannot exceed 72 bytes; accented letters and symbols take more than one.", exception.Message);
        _passwordHasher.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Theory]
    [InlineData("a", 8)]
    [InlineData("a", 72)]
    [InlineData("ç", 36)] // exactly 72 bytes
    public async Task Register_WithPasswordWithinPolicy_CreatesUser(string character, int count)
    {
        string password = string.Concat(Enumerable.Repeat(character, count));

        RegistrationResult result = await _service.Register(ValidRegistration() with { Password = password }, Ct);

        Assert.Equal($"hashed:{password}", result.User.PasswordHash);
    }

    private User GivenUserWithVerificationToken(string tokenHash, DateTime issuedAt)
    {
        User user = UserFactory.Create();
        user.IssueEmailVerificationToken(tokenHash, issuedAt.AddHours(24), issuedAt);
        _repository.GetByEmailVerificationTokenHashAsync(tokenHash, Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));
        return user;
    }

    [Fact]
    public async Task VerifyEmail_WithValidToken_VerifiesTheEmailAndConsumesTheToken()
    {
        DateTime now = DateTime.UtcNow;
        User user = GivenUserWithVerificationToken("token-hash", now);

        await _service.VerifyEmail("token-hash", now.AddMinutes(10), Ct);

        Assert.True(user.EmailVerified);
        Assert.Equal(now.AddMinutes(10), Assert.Single(user.EmailVerificationTokens).UsedAt);
    }

    [Fact]
    public async Task VerifyEmail_WithUnknownToken_ThrowsBusinessRuleException()
    {
        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.VerifyEmail("unknown-hash", DateTime.UtcNow, Ct));

        Assert.Equal("Invalid or expired verification link.", exception.Message);
    }

    [Fact]
    public async Task VerifyEmail_WithExpiredToken_ThrowsAndLeavesEmailUnverified()
    {
        DateTime now = DateTime.UtcNow;
        User user = GivenUserWithVerificationToken("token-hash", now);

        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.VerifyEmail("token-hash", now.AddHours(24), Ct));

        Assert.Equal("Invalid or expired verification link.", exception.Message);
        Assert.False(user.EmailVerified);
    }

    [Fact]
    public async Task VerifyEmail_WithAlreadyUsedToken_ThrowsBusinessRuleException()
    {
        DateTime now = DateTime.UtcNow;
        GivenUserWithVerificationToken("token-hash", now);
        await _service.VerifyEmail("token-hash", now, Ct);

        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.VerifyEmail("token-hash", now.AddMinutes(1), Ct));

        Assert.Equal("Invalid or expired verification link.", exception.Message);
    }

    [Fact]
    public async Task GetByUsername_LooksUpNormalizedUsername()
    {
        User alice = UserFactory.Create();
        _repository.GetByUsernameAsync("alice", Arg.Any<CancellationToken>()).Returns(Task.FromResult(alice));

        User found = await _service.GetByUsername("  ALICE ", Ct);

        Assert.Same(alice, found);
    }

    [Fact]
    public async Task GetByEmail_LooksUpNormalizedEmail()
    {
        User alice = UserFactory.Create();
        _repository.GetByEmailAsync("alice@example.com", Arg.Any<CancellationToken>()).Returns(Task.FromResult(alice));

        User found = await _service.GetByEmail(" Alice@Example.COM ", Ct);

        Assert.Same(alice, found);
    }

    [Fact]
    public async Task Validate_ReturnsExistingUser()
    {
        User user = GivenExistingUser();

        User found = await _service.Validate(user.Id, Ct);

        Assert.Same(user, found);
    }

    [Fact]
    public async Task Validate_WhenUserDoesNotExist_ThrowsEntityNotFoundException()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.Validate(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task ChangeStatus_OnOwnAccount_ThrowsBusinessRuleException()
    {
        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.ChangeStatus(AdminId, UserStatusEnum.Suspended, AdminId, DateTime.UtcNow, Ct));

        Assert.Equal("You cannot change your own status.", exception.Message);
        await _repository.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatus_WhenUserDoesNotExist_ThrowsEntityNotFoundException()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _service.ChangeStatus(Guid.NewGuid(), UserStatusEnum.Suspended, AdminId, DateTime.UtcNow, Ct));
    }

    [Theory]
    [InlineData(UserStatusEnum.Suspended)]
    [InlineData(UserStatusEnum.Inactive)]
    [InlineData(UserStatusEnum.Deleted)]
    public async Task ChangeStatus_AppliesRequestedStatus(UserStatusEnum status)
    {
        User user = GivenExistingUser();

        await _service.ChangeStatus(user.Id, status, AdminId, DateTime.UtcNow, Ct);

        Assert.Equal(status, user.Status);
        // The entity is tracked: the application layer's commit persists the change.
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatus_ToActive_ReactivatesSuspendedUser()
    {
        User user = GivenExistingUser();
        user.Suspend();

        await _service.ChangeStatus(user.Id, UserStatusEnum.Active, AdminId, DateTime.UtcNow, Ct);

        Assert.Equal(UserStatusEnum.Active, user.Status);
    }

    [Fact]
    public async Task ChangeStatus_OnDeletedUser_ThrowsBusinessRuleException()
    {
        User user = GivenExistingUser();
        user.Delete();

        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.ChangeStatus(user.Id, UserStatusEnum.Active, AdminId, DateTime.UtcNow, Ct));

        Assert.Equal("A deleted user cannot change status.", exception.Message);
    }

    [Fact]
    public async Task ChangeStatus_WithUndefinedStatus_LeavesUserUntouched()
    {
        // Documents current behavior: a value outside the enum is silently ignored.
        User user = GivenExistingUser();
        DateTime updatedAt = user.UpdatedAt;

        await _service.ChangeStatus(user.Id, (UserStatusEnum)999, AdminId, DateTime.UtcNow, Ct);

        Assert.Equal(UserStatusEnum.Active, user.Status);
        Assert.Equal(updatedAt, user.UpdatedAt);
    }

    [Fact]
    public async Task Edit_UpdatesProfileOfExistingUser()
    {
        User user = GivenExistingUser();
        EditUserCommand command = new()
        {
            DisplayName = "Alice Souza",
            AvatarUrl = "https://cdn.example/alice.png",
            Bio = "Backend dev",
            WebsiteUrl = "https://alice.dev",
            GithubUrl = "https://github.com/alice",
            LinkedinUrl = "https://linkedin.com/in/alice",
        };

        User edited = await _service.Edit(user.Id, command, Ct);

        Assert.Same(user, edited);
        Assert.Equal("Alice Souza", edited.DisplayName);
        Assert.Equal("https://cdn.example/alice.png", edited.AvatarUrl);
        Assert.Equal("Backend dev", edited.Bio);
        Assert.Equal("https://alice.dev", edited.WebsiteUrl);
        Assert.Equal("https://github.com/alice", edited.GithubUrl);
        Assert.Equal("https://linkedin.com/in/alice", edited.LinkedinUrl);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Edit_WhenUserDoesNotExist_ThrowsEntityNotFoundException()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _service.Edit(Guid.NewGuid(), new EditUserCommand { DisplayName = "Alice" }, Ct));
    }

    [Fact]
    public async Task ChangePassword_WithCorrectCurrentPassword_StoresNewHash()
    {
        User user = GivenExistingUser();
        ChangePasswordCommand command = new() { CurrentPassword = UserFactory.Password, NewPassword = "Outra-Senha-456" };

        await _service.ChangePassword(user.Id, command, null, DateTime.UtcNow, Ct);

        Assert.Equal("hashed:Outra-Senha-456", user.PasswordHash);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangePassword_WithWrongCurrentPassword_ThrowsBusinessRuleException()
    {
        User user = GivenExistingUser();
        ChangePasswordCommand command = new() { CurrentPassword = "senha-errada", NewPassword = "Outra-Senha-456" };

        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.ChangePassword(user.Id, command, null, DateTime.UtcNow, Ct));

        Assert.Equal("The current password is incorrect.", exception.Message);
        Assert.Equal(UserFactory.PasswordHash, user.PasswordHash);
        _passwordHasher.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Fact]
    public async Task ChangePassword_OnAccountWithoutPassword_ThrowsWithoutVerifying()
    {
        User user = GivenExistingUser(UserFactory.Create(passwordHash: null));
        ChangePasswordCommand command = new() { CurrentPassword = "qualquer", NewPassword = "Outra-Senha-456" };

        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.ChangePassword(user.Id, command, null, DateTime.UtcNow, Ct));

        Assert.Equal("The current password is incorrect.", exception.Message);
        Assert.Null(user.PasswordHash);
        _passwordHasher.DidNotReceive().Verify(Arg.Any<string>(), Arg.Any<string>());
    }

    [Theory]
    [InlineData("1234567")]
    [InlineData("ççççççççççççççççççççççççççççççççççççç")] // 37 × "ç" = 74 bytes
    public async Task ChangePassword_WithNewPasswordOutsidePolicy_ThrowsAndKeepsCurrentHash(string newPassword)
    {
        User user = GivenExistingUser();
        ChangePasswordCommand command = new() { CurrentPassword = UserFactory.Password, NewPassword = newPassword };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ChangePassword(user.Id, command, null, DateTime.UtcNow, Ct));

        Assert.Equal(UserFactory.PasswordHash, user.PasswordHash);
        _passwordHasher.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Fact]
    public async Task ChangePassword_WhenUserDoesNotExist_ThrowsEntityNotFoundException()
    {
        ChangePasswordCommand command = new() { CurrentPassword = UserFactory.Password, NewPassword = "Outra-Senha-456" };

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.ChangePassword(Guid.NewGuid(), command, null, DateTime.UtcNow, Ct));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task HasAny_ReturnsRepositoryAnswer(bool exists)
    {
        _repository.HasAnyAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(exists));

        bool result = await _service.HasAny(Ct);

        Assert.Equal(exists, result);
    }

    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private async Task<User> Authenticate(string login, string password)
        => (await AuthenticateFrom(deviceTokenHash: null, login, password)).User;

    private Task<AuthenticationResult> AuthenticateFrom(string? deviceTokenHash, string login, string password)
        => _service.Authenticate(login, password, deviceTokenHash!, MaxFailedAttempts, LockoutDuration, DateTime.UtcNow, Ct);

    /// <summary>A user that can sign in: login requires a confirmed e-mail unless the test says otherwise.</summary>
    private User GivenUserWithLogin(User? user = null, bool emailVerified = true)
    {
        user ??= UserFactory.Create();
        if (emailVerified)
            user.VerifyEmail();

        _repository.GetForLoginAsync(user.Email, true, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));
        _repository.GetForLoginAsync(user.Username, false, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));
        return user;
    }

    private UserSession GivenSession(User user, string refreshTokenHash)
    {
        UserSession session = user.StartSession(refreshTokenHash, DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        _repository.GetBySessionTokenHashAsync(refreshTokenHash, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));
        return session;
    }

    [Fact]
    public async Task Authenticate_ByEmail_ReturnsUserAndRegistersLogin()
    {
        User user = GivenUserWithLogin();

        User result = await Authenticate(" ALICE@Example.com ", UserFactory.Password);

        Assert.Same(user, result);
        Assert.NotNull(user.LastLoginAt);
        await _repository.Received(1).GetForLoginAsync("alice@example.com", true, null!, Ct);
        await _repository.DidNotReceive().GetForLoginAsync(Arg.Any<string>(), false, Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Authenticate_ByUsername_ReturnsUser()
    {
        User user = GivenUserWithLogin();

        User result = await Authenticate("  Alice ", UserFactory.Password);

        Assert.Same(user, result);
        await _repository.Received(1).GetForLoginAsync("alice", false, null!, Ct);
        await _repository.DidNotReceive().GetForLoginAsync(Arg.Any<string>(), true, Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Authenticate_WhenUserDoesNotExist_StillVerifiesAPassword()
    {
        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Authenticate("ghost@example.com", UserFactory.Password));

        Assert.Equal("Invalid credentials.", exception.Message);
        // Equal timing: BCrypt runs even though there is no account to check.
        _passwordHasher.Received(1).Verify(UserFactory.Password, Arg.Any<string>());
    }

    [Fact]
    public async Task Authenticate_OnAccountWithoutPassword_StillVerifiesAPassword()
    {
        GivenUserWithLogin(UserFactory.Create(passwordHash: null));

        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Authenticate("alice", "qualquer"));

        Assert.Equal("Invalid credentials.", exception.Message);
        _passwordHasher.Received(1).Verify("qualquer", Arg.Any<string>());
    }

    [Fact]
    public async Task Authenticate_WithWrongPassword_RecordsTheFailedAttempt()
    {
        User user = GivenUserWithLogin();

        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Authenticate("alice", "senha-errada"));

        Assert.Equal("Invalid credentials.", exception.Message);
        Assert.Null(user.LastLoginAt);
        // Counted in the database, atomically, not on the loaded (possibly stale) entity.
        await _repository.Received(1).RegisterFailedLoginAsync(
            user.Id, MaxFailedAttempts, LockoutDuration, Arg.Any<DateTime>(), Ct);
        Assert.Equal(0, user.FailedLoginCount);
    }

    [Fact]
    public async Task Authenticate_WhenLockedOut_RejectsTheRightPasswordWithoutCountingIt()
    {
        DateTime lockoutEnd = DateTime.UtcNow + LockoutDuration;
        User user = GivenUserWithLogin(UserFactory.Create().WithLoginFailures(0, lockoutEnd));

        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Authenticate("alice", UserFactory.Password));

        Assert.Equal("Invalid credentials.", exception.Message);
        await _repository.DidNotReceive().RegisterFailedLoginAsync(
            Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<TimeSpan>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        Assert.Equal(lockoutEnd, user.LockoutEnd);
        Assert.Null(user.LastLoginAt);
        // Equal timing: BCrypt runs even though the answer is already known.
        _passwordHasher.Received(1).Verify(UserFactory.Password, UserFactory.PasswordHash);
    }

    [Fact]
    public async Task Authenticate_WhenAccountIsNotActive_RejectsTheRightPassword()
    {
        User user = GivenUserWithLogin();
        user.Suspend();

        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Authenticate("alice", UserFactory.Password));

        Assert.Equal("Invalid credentials.", exception.Message);
        Assert.Null(user.LastLoginAt);
    }

    [Fact]
    public async Task Authenticate_WhenEmailIsNotVerified_RejectsTheRightPasswordLikeAWrongOne()
    {
        User user = GivenUserWithLogin(emailVerified: false);

        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Authenticate("alice", UserFactory.Password));

        // Same message as a wrong password: "confirm your e-mail" would reveal that the account exists.
        Assert.Equal("Invalid credentials.", exception.Message);
        Assert.Null(user.LastLoginAt);
        Assert.Equal(0, user.FailedLoginCount);
    }

    private const string DeviceHash = "device-hash";

    /// <summary>A user who already signed in from this browser, whose device cookie hashes to <see cref="DeviceHash"/>.</summary>
    private (User User, TrustedDevice Device) GivenUserOnTrustedDevice(User? user = null)
    {
        user = GivenUserWithLogin(user);
        TrustedDevice device = user.TrustDevice(DeviceHash, DateTime.UtcNow.AddDays(180), DateTime.UtcNow.AddMinutes(-1));
        return (user, device);
    }

    [Fact]
    public async Task Authenticate_FromUntrustedClient_ReturnsNoDeviceSoTheCallerTrustsThisOne()
    {
        GivenUserWithLogin();

        AuthenticationResult result = await AuthenticateFrom(deviceTokenHash: null, "alice", UserFactory.Password);

        Assert.Null(result.TrustedDevice);
    }

    [Fact]
    public async Task Authenticate_FromTrustedDevice_ReturnsItAndPassesTheCookieHashToTheLookup()
    {
        (User user, TrustedDevice device) = GivenUserOnTrustedDevice();

        AuthenticationResult result = await AuthenticateFrom(DeviceHash, "alice", UserFactory.Password);

        Assert.Same(user, result.User);
        Assert.Same(device, result.TrustedDevice);
        Assert.NotNull(device.LastUsedAt);
        await _repository.Received(1).GetForLoginAsync("alice", false, DeviceHash, Ct);
    }

    [Fact]
    public async Task Authenticate_FromTrustedDeviceWhileAccountIsLockedOut_SignsInAndKeepsTheLockout()
    {
        // Someone guessing elsewhere locked the account: its owner's usual browser still gets in.
        DateTime lockoutEnd = DateTime.UtcNow + LockoutDuration;
        (User user, _) = GivenUserOnTrustedDevice(UserFactory.Create().WithLoginFailures(0, lockoutEnd));

        AuthenticationResult result = await AuthenticateFrom(DeviceHash, "alice", UserFactory.Password);

        Assert.Same(user, result.User);
        Assert.NotNull(user.LastLoginAt);
        Assert.Equal(lockoutEnd, user.LockoutEnd);
    }

    [Fact]
    public async Task Authenticate_FromTrustedDeviceWithWrongPassword_CountsAgainstTheDeviceOnly()
    {
        (User user, TrustedDevice device) = GivenUserOnTrustedDevice();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => AuthenticateFrom(DeviceHash, "alice", "senha-errada"));

        await _repository.Received(1).RegisterFailedDeviceLoginAsync(
            device.Id, MaxFailedAttempts, LockoutDuration, Arg.Any<DateTime>(), Ct);
        await _repository.DidNotReceive().RegisterFailedLoginAsync(
            Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<TimeSpan>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        Assert.Null(user.LastLoginAt);
    }

    [Fact]
    public async Task Authenticate_FromLockedOutTrustedDevice_RejectsTheRightPasswordWithoutCountingIt()
    {
        (User user, TrustedDevice device) = GivenUserOnTrustedDevice();
        device.WithLoginFailures(0, DateTime.UtcNow + LockoutDuration);

        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => AuthenticateFrom(DeviceHash, "alice", UserFactory.Password));

        Assert.Equal("Invalid credentials.", exception.Message);
        Assert.Null(user.LastLoginAt);
        await _repository.DidNotReceive().RegisterFailedDeviceLoginAsync(
            Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<TimeSpan>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        _passwordHasher.Received(1).Verify(UserFactory.Password, UserFactory.PasswordHash);
    }

    [Fact]
    public async Task Authenticate_FromDeviceTrustedBeforeThePasswordChanged_IsTreatedAsUntrusted()
    {
        (User user, _) = GivenUserOnTrustedDevice();
        user.DistrustAllDevices(DateTime.UtcNow);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => AuthenticateFrom(DeviceHash, "alice", "senha-errada"));

        await _repository.Received(1).RegisterFailedLoginAsync(
            user.Id, MaxFailedAttempts, LockoutDuration, Arg.Any<DateTime>(), Ct);
        await _repository.DidNotReceive().RegisterFailedDeviceLoginAsync(
            Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<TimeSpan>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Authenticate_FromExpiredTrustedDevice_IsTreatedAsUntrusted()
    {
        User user = GivenUserWithLogin();
        user.TrustDevice(DeviceHash, DateTime.UtcNow.AddMinutes(1), DateTime.UtcNow.AddDays(-180));
        // Expired one minute from now: authenticate as of two minutes from now.
        AuthenticationResult result = await _service.Authenticate(
            "alice", UserFactory.Password, DeviceHash, MaxFailedAttempts, LockoutDuration, DateTime.UtcNow.AddMinutes(2), Ct);

        Assert.Null(result.TrustedDevice);
    }

    [Fact]
    public async Task ChangePassword_EndsEveryOtherSessionAndDistrustsEveryDevice()
    {
        User user = GivenExistingUser();
        DateTime now = DateTime.UtcNow;
        UserSession mine = user.StartSession("hash-1", now.AddDays(7), now);
        UserSession stolen = user.StartSession("hash-2", now.AddDays(7), now);
        TrustedDevice device = user.TrustDevice(DeviceHash, now.AddDays(180), now.AddMinutes(-1));
        ChangePasswordCommand command = new() { CurrentPassword = UserFactory.Password, NewPassword = "Outra-Senha-456" };

        await _service.ChangePassword(user.Id, command, mine.FamilyId, now, Ct);

        Assert.False(mine.IsRevoked);
        Assert.Equal(SessionRevocationReasonEnum.PasswordChanged, stolen.RevocationReason);
        Assert.False(user.Trusts(device, now));
        // Loaded with its sessions: GetAsync would leave RevokeAllSessions nothing to revoke.
        await _repository.Received(1).GetWithActiveSessionsAsync(user.Id, now, Ct);
    }

    [Fact]
    public async Task ChangePassword_WithoutCurrentSession_EndsThemAll()
    {
        // An access token issued before the sid claim existed: no way to tell which session is this one.
        User user = GivenExistingUser();
        UserSession session = user.StartSession("hash-1", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        ChangePasswordCommand command = new() { CurrentPassword = UserFactory.Password, NewPassword = "Outra-Senha-456" };

        await _service.ChangePassword(user.Id, command, null, DateTime.UtcNow, Ct);

        Assert.True(session.IsRevoked);
    }

    [Fact]
    public async Task ChangePassword_WithWrongCurrentPassword_KeepsEverySession()
    {
        User user = GivenExistingUser();
        UserSession session = user.StartSession("hash-1", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        ChangePasswordCommand command = new() { CurrentPassword = "senha-errada", NewPassword = "Outra-Senha-456" };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ChangePassword(user.Id, command, null, DateTime.UtcNow, Ct));

        Assert.False(session.IsRevoked);
        Assert.Null(user.TrustedDevicesValidAfter);
    }

    [Theory]
    [InlineData(UserStatusEnum.Suspended)]
    [InlineData(UserStatusEnum.Inactive)]
    [InlineData(UserStatusEnum.Deleted)]
    public async Task ChangeStatus_AwayFromActive_EndsEverySession(UserStatusEnum status)
    {
        User user = GivenExistingUser();
        UserSession session = user.StartSession("hash-1", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);

        await _service.ChangeStatus(user.Id, status, AdminId, DateTime.UtcNow, Ct);

        Assert.Equal(SessionRevocationReasonEnum.AccountInactive, session.RevocationReason);
    }

    [Fact]
    public async Task ChangeStatus_ToActive_KeepsSessions()
    {
        User user = GivenExistingUser();
        UserSession session = user.StartSession("hash-1", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);

        await _service.ChangeStatus(user.Id, UserStatusEnum.Active, AdminId, DateTime.UtcNow, Ct);

        Assert.False(session.IsRevoked);
    }

    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(30);

    private Task<ConsumedSession> ConsumeSession(string refreshTokenHash, DateTime utcNow)
        => _service.ConsumeSession(refreshTokenHash, utcNow, Grace, Ct);

    [Fact]
    public async Task ConsumeSession_WithActiveSession_ReturnsOwnerAndSessionStillActive()
    {
        User user = UserFactory.Create();
        UserSession session = GivenSession(user, "hash-1");

        ConsumedSession result = await ConsumeSession("hash-1", DateTime.UtcNow);

        Assert.Same(user, result.User);
        Assert.Same(session, result.Session);
        // The caller rotates it: revoking here would leave the rotation nothing to revoke.
        Assert.False(session.IsRevoked);
    }

    [Fact]
    public async Task ConsumeSession_WithUnknownHash_ThrowsInvalidSession()
    {
        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => ConsumeSession("unknown-hash", DateTime.UtcNow));

        Assert.Equal("Invalid or expired session.", exception.Message);
    }

    [Fact]
    public async Task ConsumeSession_WithRotatedTokenAfterGracePeriod_RevokesEverySessionAndReportsReuse()
    {
        User user = UserFactory.Create();
        UserSession stolen = GivenSession(user, "hash-1");
        DateTime now = DateTime.UtcNow;
        UserSession current = user.RotateSession(stolen, "hash-2", now.AddDays(7), now - Grace);

        RefreshTokenReuseException exception = await Assert.ThrowsAsync<RefreshTokenReuseException>(
            () => ConsumeSession("hash-1", now));

        Assert.Equal(user.Id, exception.UserId);
        // The client sees the same message as for any invalid session.
        Assert.Equal("Invalid or expired session.", exception.Message);
        Assert.Equal(SessionRevocationReasonEnum.TokenReuse, current.RevocationReason);
    }

    [Fact]
    public async Task ConsumeSession_WithRotatedTokenWithinGracePeriod_RefusesWithoutRevokingTheReplacement()
    {
        // A retry whose response got lost, or a second tab that read the cookie just before the
        // rotation: the same token twice in a few seconds is not theft.
        User user = UserFactory.Create();
        UserSession previous = GivenSession(user, "hash-1");
        DateTime now = DateTime.UtcNow;
        UserSession current = user.RotateSession(previous, "hash-2", now.AddDays(7), now.AddSeconds(-5));

        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => ConsumeSession("hash-1", now));

        Assert.IsNotType<RefreshTokenReuseException>(exception);
        Assert.False(current.IsRevoked);
    }

    [Theory]
    [InlineData(SessionRevocationReasonEnum.Logout)]
    [InlineData(SessionRevocationReasonEnum.LogoutEverywhere)]
    [InlineData(SessionRevocationReasonEnum.PasswordChanged)]
    [InlineData(SessionRevocationReasonEnum.Expired)]
    [InlineData(SessionRevocationReasonEnum.AccountInactive)]
    [InlineData(SessionRevocationReasonEnum.TokenReuse)]
    [InlineData(SessionRevocationReasonEnum.Unknown)]
    public async Task ConsumeSession_WithTokenEndedForAnyReasonButRotation_RefusesWithoutRevokingOthers(SessionRevocationReasonEnum reason)
    {
        // "Sign out everywhere" on the phone, then a new login there: the laptop's stale cookie must
        // not be taken for a stolen token and end the phone's new session.
        User user = UserFactory.Create();
        UserSession stale = GivenSession(user, "hash-1");
        UserSession other = GivenSession(user, "hash-2");
        stale.Revoke(reason, DateTime.UtcNow.AddHours(-1));

        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => ConsumeSession("hash-1", DateTime.UtcNow));

        Assert.IsNotType<RefreshTokenReuseException>(exception);
        Assert.Equal("Invalid or expired session.", exception.Message);
        Assert.False(other.IsRevoked);
    }

    [Fact]
    public async Task ConsumeSession_WithExpiredSession_RevokesItAsExpiredAndThrows()
    {
        User user = UserFactory.Create();
        UserSession session = GivenSession(user, "hash-1");

        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => ConsumeSession("hash-1", DateTime.UtcNow.AddDays(8)));

        Assert.Equal("Invalid or expired session.", exception.Message);
        Assert.Equal(SessionRevocationReasonEnum.Expired, session.RevocationReason);
    }

    [Fact]
    public async Task ConsumeSession_WhenAccountIsNotActive_RevokesEverySessionAndThrows()
    {
        User user = UserFactory.Create();
        UserSession session = GivenSession(user, "hash-1");
        UserSession other = GivenSession(user, "hash-2");
        user.Suspend();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ConsumeSession("hash-1", DateTime.UtcNow));

        Assert.Equal(SessionRevocationReasonEnum.AccountInactive, session.RevocationReason);
        Assert.Equal(SessionRevocationReasonEnum.AccountInactive, other.RevocationReason);
    }

    [Fact]
    public async Task ConsumeSession_LoadsSessionsAsOfTheGivenTime()
    {
        DateTime now = DateTime.UtcNow;

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ConsumeSession("hash-1", now));

        await _repository.Received(1).GetBySessionTokenHashAsync("hash-1", now, Ct);
    }

    [Fact]
    public async Task EndSession_RevokesTheSessionAsLogout()
    {
        User user = UserFactory.Create();
        UserSession session = GivenSession(user, "hash-1");
        DateTime now = DateTime.UtcNow;

        await _service.EndSession("hash-1", now, Ct);

        Assert.Equal(SessionRevocationReasonEnum.Logout, session.RevocationReason);
        Assert.Equal(now, session.RevokedAt);
    }

    [Fact]
    public async Task EndSession_WithUnknownHash_DoesNothing()
    {
        await _service.EndSession("unknown-hash", DateTime.UtcNow, Ct);
    }

    [Fact]
    public async Task EndAllSessions_RevokesEveryLoadedSessionAsLogoutEverywhere()
    {
        User user = UserFactory.Create();
        user.StartSession("hash-1", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        user.StartSession("hash-2", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        _repository.GetWithActiveSessionsAsync(user.Id, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));

        await _service.EndAllSessions(user.Id, DateTime.UtcNow, Ct);

        Assert.All(user.Sessions, session => Assert.Equal(SessionRevocationReasonEnum.LogoutEverywhere, session.RevocationReason));
        await _repository.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EndAllSessions_WhenUserDoesNotExist_DoesNothing()
    {
        await _service.EndAllSessions(Guid.NewGuid(), DateTime.UtcNow, Ct);
    }

    private const string GitHubUserId = "583231";

    private static ExternalLoginCommand GitHubLogin() => new()
    {
        Provider = AuthProviderEnum.GitHub,
        ProviderUserId = GitHubUserId,
        Email = "Alice@Example.com",
        EmailVerified = true,
        Username = "Alice-Dev",
        DisplayName = "Alice Silva",
        AvatarUrl = "https://avatars.githubusercontent.com/u/583231",
        ProfileUrl = "https://github.com/Alice-Dev",
    };

    private User GivenLinkedUser(User? user = null)
    {
        user ??= UserFactory.Create();
        user.LinkIdentity(AuthProviderEnum.GitHub, GitHubUserId, "old@example.com", "old-login", "https://old/avatar");
        _repository.GetByIdentityAsync(AuthProviderEnum.GitHub, GitHubUserId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(user));
        return user;
    }

    private User GivenUserWithEmail(bool emailVerified)
    {
        User user = UserFactory.Create();
        if (emailVerified)
            user.VerifyEmail();

        _repository.GetByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));
        return user;
    }

    [Fact]
    public async Task ExternalSignIn_WithLinkedIdentity_RefreshesProviderCopyAndRegistersLogin()
    {
        User user = GivenLinkedUser();

        ExternalSignInResult signIn = await _service.ExternalSignIn(GitHubLogin(), Ct);
        User result = signIn.User;

        Assert.Same(user, result);
        Assert.False(signIn.LinkedToExistingAccount);
        UserIdentity identity = Assert.Single(user.Identities);
        Assert.Equal("Alice@Example.com", identity.ProviderEmail);
        Assert.Equal("Alice-Dev", identity.ProviderUsername);
        Assert.Equal("https://avatars.githubusercontent.com/u/583231", identity.ProviderAvatarUrl);
        Assert.NotNull(identity.LastLoginAt);
        Assert.NotNull(user.LastLoginAt);
        // The provider id alone identifies the account: no lookup by e-mail, nothing created.
        await _repository.DidNotReceive().GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _repository.DidNotReceive().InsertAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExternalSignIn_WithLinkedIdentityAndUnverifiedProviderEmail_StillSignsIn()
    {
        User user = GivenLinkedUser();

        User result = (await _service.ExternalSignIn(GitHubLogin() with { Email = null, EmailVerified = false }, Ct)).User;

        Assert.Same(user, result);
    }

    [Fact]
    public async Task ExternalSignIn_WithLinkedIdentityOnInactiveAccount_ThrowsUnauthorized()
    {
        User user = GivenLinkedUser();
        user.Suspend();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.ExternalSignIn(GitHubLogin(), Ct));

        Assert.Null(user.LastLoginAt);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("  ", true)]
    [InlineData("alice@example.com", false)]
    public async Task ExternalSignIn_WithoutProviderConfirmedEmail_ThrowsWithoutTouchingAccounts(string? email, bool emailVerified)
    {
        GivenUserWithEmail(emailVerified: true);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.ExternalSignIn(GitHubLogin() with { Email = email, EmailVerified = emailVerified }, Ct));

        await _repository.DidNotReceive().GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _repository.DidNotReceive().InsertAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExternalSignIn_WithEmailOfConfirmedLocalAccount_LinksTheIdentityAndSaysSo()
    {
        User user = GivenUserWithEmail(emailVerified: true);

        ExternalSignInResult signIn = await _service.ExternalSignIn(GitHubLogin(), Ct);
        User result = signIn.User;

        Assert.Same(user, result);
        // The owner gets an e-mail: that provider account now opens their account too.
        Assert.True(signIn.LinkedToExistingAccount);
        UserIdentity identity = Assert.Single(user.Identities);
        Assert.Equal(AuthProviderEnum.GitHub, identity.Provider);
        Assert.Equal(GitHubUserId, identity.ProviderUserId);
        Assert.NotNull(identity.LastLoginAt);
        Assert.NotNull(user.LastLoginAt);
        // The local profile is the user's own: linking leaves it alone.
        Assert.Equal("alice", user.Username);
        Assert.Null(user.AvatarUrl);
        await _repository.Received(1).GetByEmailAsync("alice@example.com", Ct);
        await _repository.DidNotReceive().InsertAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExternalSignIn_WithEmailOfAnAdministrator_RefusesToLink()
    {
        User admin = GivenUserWithEmail(emailVerified: true);
        admin.SetRole(UserRoleEnum.Admin);

        ExternalAccountConflictException exception = await Assert.ThrowsAsync<ExternalAccountConflictException>(
            () => _service.ExternalSignIn(GitHubLogin(), Ct));

        Assert.Equal("An administrator account cannot be linked to an external provider.", exception.Message);
        Assert.Empty(admin.Identities);
        Assert.Null(admin.LastLoginAt);
    }

    [Fact]
    public async Task ExternalSignIn_WithEmailOfUnconfirmedLocalAccount_RefusesToLink()
    {
        User user = GivenUserWithEmail(emailVerified: false);

        await Assert.ThrowsAsync<ExternalAccountConflictException>(() => _service.ExternalSignIn(GitHubLogin(), Ct));

        Assert.Empty(user.Identities);
        Assert.False(user.EmailVerified);
        await _repository.DidNotReceive().InsertAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExternalSignIn_WithEmailOfInactiveLocalAccount_ThrowsWithoutLinking()
    {
        User user = GivenUserWithEmail(emailVerified: true);
        user.Suspend();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.ExternalSignIn(GitHubLogin(), Ct));

        Assert.Empty(user.Identities);
    }

    [Fact]
    public async Task ExternalSignIn_WithNewEmail_CreatesConfirmedAccountWithoutPassword()
    {
        ExternalSignInResult signIn = await _service.ExternalSignIn(GitHubLogin(), Ct);
        User user = signIn.User;

        // Nobody else to notify: the account was just created by this very sign-in.
        Assert.False(signIn.LinkedToExistingAccount);

        Assert.Equal("alice-dev", user.Username);
        Assert.Equal("Alice Silva", user.DisplayName);
        Assert.Equal("alice@example.com", user.Email);
        Assert.True(user.EmailVerified);
        Assert.Null(user.PasswordHash);
        Assert.Equal(UserRoleEnum.User, user.Role);
        Assert.Equal("https://avatars.githubusercontent.com/u/583231", user.AvatarUrl);
        Assert.Equal("https://github.com/Alice-Dev", user.GithubUrl);
        Assert.NotNull(user.LastLoginAt);
        UserIdentity identity = Assert.Single(user.Identities);
        Assert.Equal(GitHubUserId, identity.ProviderUserId);
        Assert.NotNull(identity.LastLoginAt);
        await _repository.Received(1).InsertAsync(user, Ct);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Alice 🚀")]
    public async Task ExternalSignIn_WithUnusableProviderName_UsesTheUsernameAsDisplayName(string? displayName)
    {
        User user = (await _service.ExternalSignIn(GitHubLogin() with { Username = "alice.silva", DisplayName = displayName }, Ct)).User;

        Assert.Equal("alice_silva", user.Username);
        Assert.Equal("alice silva", user.DisplayName);
    }

    [Fact]
    public async Task ExternalSignIn_FromGoogle_DerivesUsernameFromEmailAndSetsNoGithubUrl()
    {
        ExternalLoginCommand command = GitHubLogin() with
        {
            Provider = AuthProviderEnum.Google,
            Email = "maria.souza@gmail.com",
            Username = null,
            DisplayName = "Maria Souza",
            ProfileUrl = "https://github.com/should-be-ignored",
        };

        User user = (await _service.ExternalSignIn(command, Ct)).User;

        Assert.Equal("maria_souza", user.Username);
        Assert.Null(user.GithubUrl);
        Assert.Equal(AuthProviderEnum.Google, Assert.Single(user.Identities).Provider);
    }

    [Fact]
    public async Task ExternalSignIn_WhenUsernameIsTaken_AppendsANumericSuffix()
    {
        _repository.GetByUsernameAsync("alice-dev", Arg.Any<CancellationToken>()).Returns(Task.FromResult(UserFactory.Create()));

        User user = (await _service.ExternalSignIn(GitHubLogin(), Ct)).User;

        Assert.Matches(@"^alice-dev\d{4}$", user.Username);
    }

    [Fact]
    public async Task ExternalSignIn_WhenSeedHasNoUsableCharacters_FallsBackToUser()
    {
        User user = (await _service.ExternalSignIn(GitHubLogin() with { Username = null, Email = "+++@example.com" }, Ct)).User;

        Assert.Equal("user", user.Username);
    }

    [Fact]
    public async Task ExternalSignIn_WhenNoFreeUsernameIsFound_ThrowsBusinessRuleException()
    {
        _repository.GetByUsernameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(UserFactory.Create()));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ExternalSignIn(GitHubLogin(), Ct));

        await _repository.DidNotReceive().InsertAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }
}

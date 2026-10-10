using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.CrossCutting.Security;
using GoArchUI.Core.Domain.UserIdentities.Entity;
using GoArchUI.Core.Domain.UserIdentities.Enums;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.Users.Repository;
using GoArchUI.Core.Domain.Users.Service;
using GoArchUI.Core.Domain.UserSessions.Entity;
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
        _repository.GetBySessionTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<User>(null!));
        _repository.GetByEmailVerificationTokenHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<User>(null!));
        _repository.GetWithActiveSessionsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult<User>(null!));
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
            () => _service.ChangeStatus(AdminId, UserStatusEnum.Suspended, AdminId, Ct));

        Assert.Equal("You cannot change your own status.", exception.Message);
        await _repository.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatus_WhenUserDoesNotExist_ThrowsEntityNotFoundException()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(
            () => _service.ChangeStatus(Guid.NewGuid(), UserStatusEnum.Suspended, AdminId, Ct));
    }

    [Theory]
    [InlineData(UserStatusEnum.Suspended)]
    [InlineData(UserStatusEnum.Inactive)]
    [InlineData(UserStatusEnum.Deleted)]
    public async Task ChangeStatus_AppliesRequestedStatus(UserStatusEnum status)
    {
        User user = GivenExistingUser();

        await _service.ChangeStatus(user.Id, status, AdminId, Ct);

        Assert.Equal(status, user.Status);
        // The entity is tracked: the application layer's commit persists the change.
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatus_ToActive_ReactivatesSuspendedUser()
    {
        User user = GivenExistingUser();
        user.Suspend();

        await _service.ChangeStatus(user.Id, UserStatusEnum.Active, AdminId, Ct);

        Assert.Equal(UserStatusEnum.Active, user.Status);
    }

    [Fact]
    public async Task ChangeStatus_OnDeletedUser_ThrowsBusinessRuleException()
    {
        User user = GivenExistingUser();
        user.Delete();

        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.ChangeStatus(user.Id, UserStatusEnum.Active, AdminId, Ct));

        Assert.Equal("A deleted user cannot change status.", exception.Message);
    }

    [Fact]
    public async Task ChangeStatus_WithUndefinedStatus_LeavesUserUntouched()
    {
        // Documents current behavior: a value outside the enum is silently ignored.
        User user = GivenExistingUser();
        DateTime updatedAt = user.UpdatedAt;

        await _service.ChangeStatus(user.Id, (UserStatusEnum)999, AdminId, Ct);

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

        await _service.ChangePassword(user.Id, command, Ct);

        Assert.Equal("hashed:Outra-Senha-456", user.PasswordHash);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangePassword_WithWrongCurrentPassword_ThrowsBusinessRuleException()
    {
        User user = GivenExistingUser();
        ChangePasswordCommand command = new() { CurrentPassword = "senha-errada", NewPassword = "Outra-Senha-456" };

        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.ChangePassword(user.Id, command, Ct));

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
            () => _service.ChangePassword(user.Id, command, Ct));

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

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ChangePassword(user.Id, command, Ct));

        Assert.Equal(UserFactory.PasswordHash, user.PasswordHash);
        _passwordHasher.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Fact]
    public async Task ChangePassword_WhenUserDoesNotExist_ThrowsEntityNotFoundException()
    {
        ChangePasswordCommand command = new() { CurrentPassword = UserFactory.Password, NewPassword = "Outra-Senha-456" };

        await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.ChangePassword(Guid.NewGuid(), command, Ct));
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

    private Task<User> Authenticate(string login, string password)
        => _service.Authenticate(login, password, MaxFailedAttempts, LockoutDuration, DateTime.UtcNow, Ct);

    /// <summary>A user that can sign in: login requires a confirmed e-mail unless the test says otherwise.</summary>
    private User GivenUserWithLogin(User? user = null, bool emailVerified = true)
    {
        user ??= UserFactory.Create();
        if (emailVerified)
            user.VerifyEmail();

        _repository.GetByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));
        _repository.GetByUsernameAsync(user.Username, Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));
        return user;
    }

    private UserSession GivenSession(User user, string refreshTokenHash)
    {
        UserSession session = user.StartSession(refreshTokenHash, DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        _repository.GetBySessionTokenHashAsync(refreshTokenHash, Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));
        return session;
    }

    [Fact]
    public async Task Authenticate_ByEmail_ReturnsUserAndRegistersLogin()
    {
        User user = GivenUserWithLogin();

        User result = await Authenticate(" ALICE@Example.com ", UserFactory.Password);

        Assert.Same(user, result);
        Assert.NotNull(user.LastLoginAt);
        await _repository.Received(1).GetByEmailAsync("alice@example.com", Ct);
        await _repository.DidNotReceive().GetByUsernameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Authenticate_ByUsername_ReturnsUser()
    {
        User user = GivenUserWithLogin();

        User result = await Authenticate("  Alice ", UserFactory.Password);

        Assert.Same(user, result);
        await _repository.Received(1).GetByUsernameAsync("alice", Ct);
        await _repository.DidNotReceive().GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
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
        Assert.Equal(1, user.FailedLoginCount);
        Assert.Null(user.LastLoginAt);
    }

    [Fact]
    public async Task Authenticate_WithWrongPasswordMaxTimes_LocksTheAccount()
    {
        User user = GivenUserWithLogin();

        for (int i = 0; i < MaxFailedAttempts; i++)
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Authenticate("alice", "senha-errada"));

        Assert.True(user.IsLockedOut(DateTime.UtcNow));
    }

    [Fact]
    public async Task Authenticate_WhenLockedOut_RejectsTheRightPasswordWithoutCountingIt()
    {
        User user = GivenUserWithLogin();
        user.RegisterFailedLogin(maxAttempts: 1, LockoutDuration, DateTime.UtcNow);
        DateTime? lockoutEnd = user.LockoutEnd;

        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Authenticate("alice", UserFactory.Password));

        Assert.Equal("Invalid credentials.", exception.Message);
        Assert.Equal(0, user.FailedLoginCount);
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

    [Fact]
    public async Task ConsumeSession_WithActiveSession_RevokesItAndReturnsOwner()
    {
        User user = UserFactory.Create();
        UserSession session = GivenSession(user, "hash-1");

        User result = await _service.ConsumeSession("hash-1", DateTime.UtcNow, Ct);

        Assert.Same(user, result);
        Assert.True(session.IsRevoked);
    }

    [Fact]
    public async Task ConsumeSession_WithUnknownHash_ThrowsInvalidSession()
    {
        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.ConsumeSession("unknown-hash", DateTime.UtcNow, Ct));

        Assert.Equal("Invalid or expired session.", exception.Message);
    }

    [Fact]
    public async Task ConsumeSession_WithRevokedSession_RevokesEverySessionAndReportsReuse()
    {
        User user = UserFactory.Create();
        UserSession stolen = GivenSession(user, "hash-1");
        UserSession current = GivenSession(user, "hash-2");
        stolen.Revoke();

        RefreshTokenReuseException exception = await Assert.ThrowsAsync<RefreshTokenReuseException>(
            () => _service.ConsumeSession("hash-1", DateTime.UtcNow, Ct));

        Assert.Equal(user.Id, exception.UserId);
        // The client sees the same message as for any invalid session.
        Assert.Equal("Invalid or expired session.", exception.Message);
        Assert.True(current.IsRevoked);
    }

    [Fact]
    public async Task ConsumeSession_WithExpiredSession_RevokesItAndThrows()
    {
        User user = UserFactory.Create();
        UserSession session = GivenSession(user, "hash-1");

        UnauthorizedAccessException exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.ConsumeSession("hash-1", DateTime.UtcNow.AddDays(8), Ct));

        Assert.Equal("Invalid or expired session.", exception.Message);
        Assert.True(session.IsRevoked);
    }

    [Fact]
    public async Task ConsumeSession_WhenAccountIsNotActive_RevokesItAndThrows()
    {
        User user = UserFactory.Create();
        UserSession session = GivenSession(user, "hash-1");
        user.Suspend();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.ConsumeSession("hash-1", DateTime.UtcNow, Ct));

        Assert.True(session.IsRevoked);
    }

    [Fact]
    public async Task EndSession_RevokesTheSession()
    {
        User user = UserFactory.Create();
        UserSession session = GivenSession(user, "hash-1");

        await _service.EndSession("hash-1", Ct);

        Assert.True(session.IsRevoked);
    }

    [Fact]
    public async Task EndSession_WithUnknownHash_DoesNothing()
    {
        await _service.EndSession("unknown-hash", Ct);
    }

    [Fact]
    public async Task EndAllSessions_RevokesEveryLoadedSession()
    {
        User user = UserFactory.Create();
        user.StartSession("hash-1", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        user.StartSession("hash-2", DateTime.UtcNow.AddDays(7), DateTime.UtcNow);
        _repository.GetWithActiveSessionsAsync(user.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult(user));

        await _service.EndAllSessions(user.Id, Ct);

        Assert.All(user.Sessions, session => Assert.True(session.IsRevoked));
        await _repository.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EndAllSessions_WhenUserDoesNotExist_DoesNothing()
    {
        await _service.EndAllSessions(Guid.NewGuid(), Ct);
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

        User result = await _service.ExternalSignIn(GitHubLogin(), Ct);

        Assert.Same(user, result);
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

        User result = await _service.ExternalSignIn(GitHubLogin() with { Email = null, EmailVerified = false }, Ct);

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
    public async Task ExternalSignIn_WithEmailOfConfirmedLocalAccount_LinksTheIdentity()
    {
        User user = GivenUserWithEmail(emailVerified: true);

        User result = await _service.ExternalSignIn(GitHubLogin(), Ct);

        Assert.Same(user, result);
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
        User user = await _service.ExternalSignIn(GitHubLogin(), Ct);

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
        User user = await _service.ExternalSignIn(GitHubLogin() with { Username = "alice.silva", DisplayName = displayName }, Ct);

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

        User user = await _service.ExternalSignIn(command, Ct);

        Assert.Equal("maria_souza", user.Username);
        Assert.Null(user.GithubUrl);
        Assert.Equal(AuthProviderEnum.Google, Assert.Single(user.Identities).Provider);
    }

    [Fact]
    public async Task ExternalSignIn_WhenUsernameIsTaken_AppendsANumericSuffix()
    {
        _repository.GetByUsernameAsync("alice-dev", Arg.Any<CancellationToken>()).Returns(Task.FromResult(UserFactory.Create()));

        User user = await _service.ExternalSignIn(GitHubLogin(), Ct);

        Assert.Matches(@"^alice-dev\d{4}$", user.Username);
    }

    [Fact]
    public async Task ExternalSignIn_WhenSeedHasNoUsableCharacters_FallsBackToUser()
    {
        User user = await _service.ExternalSignIn(GitHubLogin() with { Username = null, Email = "+++@example.com" }, Ct);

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

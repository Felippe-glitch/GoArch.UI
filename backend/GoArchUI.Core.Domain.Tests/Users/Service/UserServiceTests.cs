using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.CrossCutting.Security;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.Users.Repository;
using GoArchUI.Core.Domain.Users.Service;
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

        User user = await _service.Register(command, Ct);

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
        User user = await _service.Register(ValidRegistration(), Ct);

        Assert.Equal(UserRoleEnum.User, user.Role);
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
    public async Task Register_WhenEmailIsTaken_ThrowsBusinessRuleException()
    {
        _repository.GetByEmailAsync("alice@example.com", Arg.Any<CancellationToken>()).Returns(Task.FromResult(UserFactory.Create()));

        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.Register(ValidRegistration(), Ct));

        Assert.Equal("A user with this email already exists.", exception.Message);
        await _repository.DidNotReceive().InsertAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Register_WithoutPassword_ThrowsBusinessRuleException(string? password)
    {
        BusinessRuleException exception = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.Register(ValidRegistration() with { Password = password }, Ct));

        Assert.Equal("Password cannot be null or empty.", exception.Message);
        await _repository.DidNotReceive().InsertAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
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
}

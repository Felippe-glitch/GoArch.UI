using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.CrossCutting.Security;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
using GoArchUI.Core.Domain.Users.Repository;

namespace GoArchUI.Core.Domain.Users.Service;

public class UserService(IUserRepository userRepository, IPasswordHasher passwordHasher) : IUserService
{
    public async Task<User> Register(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        if (await userRepository.GetByUsernameAsync(User.NormalizeUsername(command.Username), cancellationToken) is not null)
            throw new BusinessRuleException("A user with this username already exists.");

        if (await userRepository.GetByEmailAsync(User.NormalizeEmail(command.Email), cancellationToken) is not null)
            throw new BusinessRuleException("A user with this email already exists.");

        if(string.IsNullOrEmpty(command.Password))
            throw new BusinessRuleException("Password cannot be null or empty.");
        
        string passwordHash = passwordHasher.Hash(command.Password);

        User user = new(command.Username, command.DisplayName, command.Email, passwordHash, command.Role);
        await userRepository.InsertAsync(user, cancellationToken);

        return user;
    }

    public async Task<User> GetByUsername(string username, CancellationToken cancellationToken)
        => await userRepository.GetByUsernameAsync(User.NormalizeUsername(username), cancellationToken);

    public async Task<User> GetByEmail(string email, CancellationToken cancellationToken)
        => await userRepository.GetByEmailAsync(User.NormalizeEmail(email), cancellationToken);

    public async Task<User> Validate(Guid id, CancellationToken cancellationToken)
        => await userRepository.GetAsync(id, cancellationToken)
           ?? throw new EntityNotFoundException(nameof(User));

    public async Task ChangeStatus(
        Guid id,
        UserStatusEnum status,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        if (id == actorId)
            throw new BusinessRuleException("You cannot change your own status.");

        User user = await Validate(id, cancellationToken);

        switch (status)
        {
            case UserStatusEnum.Active: user.Activate(); break;
            case UserStatusEnum.Suspended: user.Suspend(); break;
            case UserStatusEnum.Inactive: user.Deactivate(); break;
            case UserStatusEnum.Deleted: user.Delete(); break;
        }
    }
    public async Task<User> Edit(Guid id, EditUserCommand command, CancellationToken cancellationToken)
    {
        User User = await Validate(id, cancellationToken);

        User.UpdateProfile(command.DisplayName, command.AvatarUrl, command.Bio, command.WebsiteUrl, command.GithubUrl, command.LinkedinUrl);

        return User;
    }
    public async Task ChangePassword(Guid id, ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        User user = await Validate(id, cancellationToken);

        // Accounts created through external providers have no local password to compare against.
        if (user.PasswordHash is null || !passwordHasher.Verify(command.CurrentPassword, user.PasswordHash))
        {
            throw new BusinessRuleException("The current password is incorrect.");
        }

        string passwordHash = passwordHasher.Hash(command.NewPassword);

        user.SetPasswordHash(passwordHash);
    }

    public async Task<bool> HasAny(CancellationToken cancellationToken) => await userRepository.HasAnyAsync(cancellationToken);

}

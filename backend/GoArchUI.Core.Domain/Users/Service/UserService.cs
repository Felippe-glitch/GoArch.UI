using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
using GoArchUI.Core.Domain.Users.Repository;

namespace GoArchUI.Core.Domain.Users.Service;

public class UserService(IUserRepository userRepository) : IUserService
{
    public async Task<User> Register(RegisterUserCommand command, CancellationToken cancellationToken = default)
    {
        if (await userRepository.GetByUsernameAsync(User.NormalizeUsername(command.Username), cancellationToken) is not null)
            throw new BusinessRuleException("A user with this username already exists.");

        if (await userRepository.GetByEmailAsync(User.NormalizeEmail(command.Email), cancellationToken) is not null)
            throw new BusinessRuleException("A user with this email already exists.");

        User user = new(command.Username, command.DisplayName, command.Email, command.PasswordHash, command.Role);
        await userRepository.InsertAsync(user, cancellationToken);

        return user;
    }

    public async Task<User> GetByUsername(string username, CancellationToken cancellationToken = default)
        => await userRepository.GetByUsernameAsync(User.NormalizeUsername(username), cancellationToken);

    public async Task<User> GetByEmail(string email, CancellationToken cancellationToken = default)
        => await userRepository.GetByEmailAsync(User.NormalizeEmail(email), cancellationToken);

    public async Task<User> Validate(Guid id, CancellationToken cancellationToken = default)
        => await userRepository.GetAsync(id, cancellationToken)
           ?? throw new EntityNotFoundException(nameof(User));

    public async Task<User> ChangeStatus(
        Guid id,
        UserStatus status,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        if (id == actorId)
            throw new BusinessRuleException("You cannot change your own status.");

        User user = await Validate(id, cancellationToken);

        switch (status)
        {
            case UserStatus.Active: user.Activate(); break;
            case UserStatus.Suspended: user.Suspend(); break;
            case UserStatus.Inactive: user.Deactivate(); break;
            case UserStatus.Deleted: user.Delete(); break;
        }

        await userRepository.UpdateAsync(user, cancellationToken);
        return user;
    }

    public async Task<bool> HasAny(CancellationToken cancellationToken = default)
        => await userRepository.HasAnyAsync(cancellationToken);
}

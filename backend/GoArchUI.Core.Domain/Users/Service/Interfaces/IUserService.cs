using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Users.Interfaces.Service;

public interface IUserService
{
    Task<User> Register(RegisterUserCommand command, CancellationToken cancellationToken);
    Task<User> GetByUsername(string username, CancellationToken cancellationToken);
    Task<User> GetByEmail(string email, CancellationToken cancellationToken);
    Task<User> Validate(Guid id, CancellationToken cancellationToken);
    Task ChangeStatus(Guid id, UserStatusEnum status, Guid actorId, CancellationToken cancellationToken);
    Task<User> Edit(Guid id, EditUserCommand command, CancellationToken cancellationToken);
    Task ChangePassword(Guid id, ChangePasswordCommand command, CancellationToken cancellationToken);
    Task<bool> HasAny(CancellationToken cancellationToken );
}

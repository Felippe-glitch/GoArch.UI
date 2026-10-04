using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Users.Interfaces.Service;

public interface IUserService
{
    Task<User> Register(RegisterUserCommand command, CancellationToken cancellationToken = default);
    Task<User> GetByUsername(string username, CancellationToken cancellationToken = default);
    Task<User> GetByEmail(string email, CancellationToken cancellationToken = default);
    Task<User> Validate(Guid id, CancellationToken cancellationToken = default);
    Task<User> ChangeStatus(Guid id, UserStatus status, Guid actorId, CancellationToken cancellationToken = default);
    Task<bool> HasAny(CancellationToken cancellationToken = default);
}

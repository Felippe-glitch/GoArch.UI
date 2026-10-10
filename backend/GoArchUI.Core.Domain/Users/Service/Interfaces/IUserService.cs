using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.Users.Service;

namespace GoArchUI.Core.Domain.Users.Interfaces.Service;

public interface IUserService
{
    /// <summary>
    /// Creates the account, unless the e-mail is already taken: then nothing is created and the
    /// existing owner is returned, so the caller can answer the same way in both cases. A taken
    /// username still throws, since usernames are public anyway.
    /// </summary>
    Task<RegistrationResult> Register(RegisterUserCommand command, CancellationToken cancellationToken);

    /// <summary>Confirms the e-mail behind a verification token hash and consumes the token.</summary>
    Task VerifyEmail(string tokenHash, DateTime utcNow, CancellationToken cancellationToken);

    Task<User> GetByUsername(string username, CancellationToken cancellationToken);
    Task<User> GetByEmail(string email, CancellationToken cancellationToken);
    Task<User> Validate(Guid id, CancellationToken cancellationToken);
    Task ChangeStatus(Guid id, UserStatusEnum status, Guid actorId, CancellationToken cancellationToken);
    Task<User> Edit(Guid id, EditUserCommand command, CancellationToken cancellationToken);
    Task ChangePassword(Guid id, ChangePasswordCommand command, CancellationToken cancellationToken);
    Task<bool> HasAny(CancellationToken cancellationToken );

    /// <summary>
    /// Checks a login (e-mail or username) and password, then registers the successful login.
    /// Every rejection throws the same <see cref="UnauthorizedAccessException"/>; a wrong password is
    /// already counted in the database (and may lock the account) when it throws, so a rejection
    /// leaves nothing for the caller to commit.
    /// </summary>
    Task<User> Authenticate(string login, string password, int maxFailedAttempts, TimeSpan lockoutDuration, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>
    /// Validates the session behind a refresh token hash and revokes it, since each refresh token is
    /// single-use; the caller then starts the replacement session. Rejections revoke what they must
    /// before throwing (a reused token revokes every session), so the caller must commit even then.
    /// </summary>
    Task<User> ConsumeSession(string refreshTokenHash, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Revokes the session behind a refresh token hash. Unknown or already ended sessions are ignored.</summary>
    Task EndSession(string refreshTokenHash, CancellationToken cancellationToken);

    /// <summary>Revokes every active session of the user. An unknown user is ignored.</summary>
    Task EndAllSessions(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Signs in someone a provider (GitHub, Google) just authenticated: the user already linked to
    /// that provider account, or else the local account with the same confirmed e-mail (linked now),
    /// or else a new account without password. Throws <see cref="UnauthorizedAccessException"/> when
    /// the provider confirmed no e-mail or the account is not active, and
    /// <c>ExternalAccountConflictException</c> when the e-mail belongs to an unconfirmed local account.
    /// Nothing needs saving after a rejection.
    /// </summary>
    Task<User> ExternalSignIn(ExternalLoginCommand command, CancellationToken cancellationToken);
}

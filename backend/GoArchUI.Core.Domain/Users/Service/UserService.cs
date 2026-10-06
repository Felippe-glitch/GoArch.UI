using System.Text;
using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.EmailVerificationTokens.Entity;
using GoArchUI.Core.CrossCutting.Security;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
using GoArchUI.Core.Domain.Users.Repository;
using GoArchUI.Core.Domain.UserSessions.Entity;

namespace GoArchUI.Core.Domain.Users.Service;

public class UserService(IUserRepository userRepository, IPasswordHasher passwordHasher) : IUserService
{
    /// <summary>Hash of a random password, computed once per process, to verify against when there is no real one.</summary>
    private static string _dummyPasswordHash;

    public async Task<RegistrationResult> Register(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        EnsurePasswordPolicy(command.Password);

        // Usernames are public (profile URLs), so saying one is taken reveals nothing new.
        if (await userRepository.GetByUsernameAsync(User.NormalizeUsername(command.Username), cancellationToken) is not null)
            throw new BusinessRuleException("A user with this username already exists.");

        // Hashed before the e-mail lookup so both outcomes pay for BCrypt: response time must not
        // reveal whether the address is registered.
        string passwordHash = passwordHasher.Hash(command.Password);

        User existing = await userRepository.GetByEmailAsync(User.NormalizeEmail(command.Email), cancellationToken);
        if (existing is not null)
            return new RegistrationResult(existing, IsNewAccount: false);

        User user = new(command.Username, command.DisplayName, command.Email, passwordHash, command.Role);
        await userRepository.InsertAsync(user, cancellationToken);

        return new RegistrationResult(user, IsNewAccount: true);
    }

    public async Task VerifyEmail(string tokenHash, DateTime utcNow, CancellationToken cancellationToken)
    {
        User user = await userRepository.GetByEmailVerificationTokenHashAsync(tokenHash, cancellationToken);
        EmailVerificationToken token = user?.FindEmailVerificationToken(tokenHash);

        // Unknown, expired and already used tokens look the same to the client.
        if (token is null || !token.IsValid(utcNow))
            throw new BusinessRuleException("Invalid or expired verification link.");

        token.MarkAsUsed(utcNow);
        user.VerifyEmail();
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
        EnsurePasswordPolicy(command.NewPassword);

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

    public async Task<User> Authenticate(
        string login,
        string password,
        int maxFailedAttempts,
        TimeSpan lockoutDuration,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        // Usernames cannot contain '@', so its presence tells an e-mail apart.
        User user = login.Contains('@')
            ? await userRepository.GetByEmailAsync(User.NormalizeEmail(login), cancellationToken)
            : await userRepository.GetByUsernameAsync(User.NormalizeUsername(login), cancellationToken);

        // No account, or one created through an external provider (no password). BCrypt runs anyway:
        // answering faster here would let response times reveal which logins exist.
        if (user?.PasswordHash is null)
        {
            _dummyPasswordHash ??= passwordHasher.Hash(Guid.NewGuid().ToString());
            passwordHasher.Verify(password, _dummyPasswordHash);
            throw InvalidCredentials();
        }

        // A locked account refuses even the right password. Verifying anyway keeps the timing equal
        // and doesn't count the attempt, so the lockout isn't extended.
        if (user.IsLockedOut(utcNow))
        {
            passwordHasher.Verify(password, user.PasswordHash);
            throw InvalidCredentials();
        }

        if (!passwordHasher.Verify(password, user.PasswordHash))
        {
            user.RegisterFailedLogin(maxFailedAttempts, lockoutDuration, utcNow);
            throw InvalidCredentials();
        }

        // An unconfirmed e-mail gets the same answer as a wrong password. Saying "confirm your
        // e-mail" here would let anyone register an address and then probe whether the account
        // was really created (new address) or the address was already taken (no account).
        if (!user.IsActive || !user.EmailVerified)
            throw InvalidCredentials();

        user.RegisterLogin();
        return user;
    }

    public async Task<User> ConsumeSession(string refreshTokenHash, DateTime utcNow, CancellationToken cancellationToken)
    {
        User user = await userRepository.GetBySessionTokenHashAsync(refreshTokenHash, cancellationToken)
                    ?? throw InvalidSession();

        // Always found: the repository loads this session even when it is already revoked.
        UserSession session = user.FindSession(refreshTokenHash);

        if (session.IsRevoked)
        {
            user.RevokeAllSessions();
            throw new RefreshTokenReuseException(user.Id);
        }

        if (!session.IsActive(utcNow) || !user.IsActive)
        {
            session.Revoke();
            throw InvalidSession();
        }

        session.Revoke();
        return user;
    }

    public async Task EndSession(string refreshTokenHash, CancellationToken cancellationToken)
    {
        User user = await userRepository.GetBySessionTokenHashAsync(refreshTokenHash, cancellationToken);

        user?.FindSession(refreshTokenHash).Revoke();
    }

    public async Task EndAllSessions(Guid userId, CancellationToken cancellationToken)
    {
        // Not GetAsync: RevokeAllSessions only reaches the sessions that were loaded.
        User user = await userRepository.GetWithActiveSessionsAsync(userId, cancellationToken);

        user?.RevokeAllSessions();
    }

    /// <summary>
    /// Every path that sets a password goes through here before hashing. Length only, no
    /// composition rules (NIST SP 800-63B). Login does not apply it, so older passwords keep working.
    /// </summary>
    private static void EnsurePasswordPolicy(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < User.PasswordMinLength)
            throw new BusinessRuleException($"Password must have at least {User.PasswordMinLength} characters.");

        if (Encoding.UTF8.GetByteCount(password) > User.PasswordMaxBytes)
            throw new BusinessRuleException(
                $"Password cannot exceed {User.PasswordMaxBytes} bytes; accented letters and symbols take more than one.");
    }

    private static UnauthorizedAccessException InvalidCredentials() => new("Invalid credentials.");

    private static UnauthorizedAccessException InvalidSession() => new("Invalid or expired session.");
}

using System.Security.Cryptography;
using System.Text;
using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.EmailVerificationTokens.Entity;
using GoArchUI.Core.CrossCutting.Security;
using GoArchUI.Core.Domain.TrustedDevices.Entity;
using GoArchUI.Core.Domain.UserIdentities.Entity;
using GoArchUI.Core.Domain.UserIdentities.Enums;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
using GoArchUI.Core.Domain.Users.Repository;
using GoArchUI.Core.Domain.UserSessions.Entity;
using GoArchUI.Core.Domain.UserSessions.Enums;

namespace GoArchUI.Core.Domain.Users.Service;

public class UserService(IUserRepository userRepository, IPasswordHasher passwordHasher) : IUserService
{
    /// <summary>Hash of a random password, computed once per process, to verify against when there is no real one.</summary>
    private static string _dummyPasswordHash;

    /// <summary>Room left in generated usernames for the suffix that resolves collisions.</summary>
    private const int UsernameSuffixDigits = 4;
    private const int MaxUsernameAttempts = 10;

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
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        if (id == actorId)
            throw new BusinessRuleException("You cannot change your own status.");

        // Sessions loaded so a suspension can end them.
        User user = await userRepository.GetWithActiveSessionsAsync(id, utcNow, cancellationToken)
                    ?? throw new EntityNotFoundException(nameof(User));

        switch (status)
        {
            case UserStatusEnum.Active: user.Activate(); break;
            case UserStatusEnum.Suspended: user.Suspend(); break;
            case UserStatusEnum.Inactive: user.Deactivate(); break;
            case UserStatusEnum.Deleted: user.Delete(); break;
        }

        // Refresh already refuses an inactive account, but its sessions must end now, not linger
        // until a reactivation brings them back to life.
        if (!user.IsActive)
            user.RevokeAllSessions(SessionRevocationReasonEnum.AccountInactive, utcNow);
    }
    public async Task<User> Edit(Guid id, EditUserCommand command, CancellationToken cancellationToken)
    {
        User User = await Validate(id, cancellationToken);

        User.UpdateProfile(command.DisplayName, command.AvatarUrl, command.Bio, command.WebsiteUrl, command.GithubUrl, command.LinkedinUrl);

        return User;
    }
    public async Task ChangePassword(
        Guid id,
        ChangePasswordCommand command,
        Guid? keepSessionFamilyId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        EnsurePasswordPolicy(command.NewPassword);

        // Sessions loaded so the others can be ended.
        User user = await userRepository.GetWithActiveSessionsAsync(id, utcNow, cancellationToken)
                    ?? throw new EntityNotFoundException(nameof(User));

        // Accounts created through external providers have no local password to compare against.
        if (user.PasswordHash is null || !passwordHasher.Verify(command.CurrentPassword, user.PasswordHash))
        {
            throw new BusinessRuleException("The current password is incorrect.");
        }

        string passwordHash = passwordHasher.Hash(command.NewPassword);

        user.SetPasswordHash(passwordHash);

        // A new password is how a user takes the account back: whoever else holds a session, or
        // trusted a device with the old password, is out. Only the device making the change stays.
        user.RevokeAllSessions(SessionRevocationReasonEnum.PasswordChanged, utcNow, exceptFamilyId: keepSessionFamilyId);
        user.DistrustAllDevices(utcNow);
    }

    public async Task<bool> HasAny(CancellationToken cancellationToken) => await userRepository.HasAnyAsync(cancellationToken);

    public async Task<AuthenticationResult> Authenticate(
        string login,
        string password,
        string trustedDeviceTokenHash,
        int maxFailedAttempts,
        TimeSpan lockoutDuration,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        // Usernames cannot contain '@', so its presence tells an e-mail apart.
        bool isEmail = login.Contains('@');
        User user = await userRepository.GetForLoginAsync(
            isEmail ? User.NormalizeEmail(login) : User.NormalizeUsername(login),
            isEmail,
            trustedDeviceTokenHash,
            cancellationToken);

        // No account, or one created through an external provider (no password). BCrypt runs anyway:
        // answering faster here would let response times reveal which logins exist.
        if (user?.PasswordHash is null)
        {
            _dummyPasswordHash ??= passwordHasher.Hash(Guid.NewGuid().ToString());
            passwordHasher.Verify(password, _dummyPasswordHash);
            throw InvalidCredentials();
        }

        // A device where the password was already proven has its own count and lockout; every other
        // client shares the account's. Guessing from elsewhere then never locks the owner out of
        // their usual devices.
        TrustedDevice device = user.FindTrustedDevice(trustedDeviceTokenHash);
        if (!user.Trusts(device, utcNow))
            device = null;

        // A locked account (or device) refuses even the right password. Verifying anyway keeps the
        // timing equal and doesn't count the attempt, so the lockout isn't extended.
        if (device?.IsLockedOut(utcNow) ?? user.IsLockedOut(utcNow))
        {
            passwordHasher.Verify(password, user.PasswordHash);
            throw InvalidCredentials();
        }

        if (!passwordHasher.Verify(password, user.PasswordHash))
        {
            // Straight to the database, atomically: the count loaded above may already be stale if
            // other guesses for this account are running in parallel.
            if (device is null)
                await userRepository.RegisterFailedLoginAsync(user.Id, maxFailedAttempts, lockoutDuration, utcNow, cancellationToken);
            else
                await userRepository.RegisterFailedDeviceLoginAsync(device.Id, maxFailedAttempts, lockoutDuration, utcNow, cancellationToken);

            throw InvalidCredentials();
        }

        // An unconfirmed e-mail gets the same answer as a wrong password. Saying "confirm your
        // e-mail" here would let anyone register an address and then probe whether the account
        // was really created (new address) or the address was already taken (no account).
        if (!user.IsActive || !user.EmailVerified)
            throw InvalidCredentials();

        if (device is null)
            user.RegisterLogin();
        else
            user.RegisterLogin(device, utcNow);

        return new AuthenticationResult(user, device);
    }

    public async Task<ConsumedSession> ConsumeSession(
        string refreshTokenHash,
        DateTime utcNow,
        TimeSpan rotationGracePeriod,
        CancellationToken cancellationToken)
    {
        User user = await userRepository.GetBySessionTokenHashAsync(refreshTokenHash, utcNow, cancellationToken)
                    ?? throw InvalidSession();

        // Always found: the repository loads this session even when it is already revoked.
        UserSession session = user.FindSession(refreshTokenHash);

        if (session.IsRevoked)
        {
            // Only a rotated token proves a copy exists: its owner already moved on to the replacement,
            // so whoever brings it back holds a copy. Any other end (logout, logout everywhere, expiry,
            // a password change) is just a stale cookie and gets an ordinary 401. So does a rotated
            // token right after its rotation: a retry whose response got lost on the way, or a second
            // tab that read the cookie just before it changed.
            if (session.WasRotated && utcNow - session.RevokedAt!.Value >= rotationGracePeriod)
            {
                user.RevokeAllSessions(SessionRevocationReasonEnum.TokenReuse, utcNow);
                throw new RefreshTokenReuseException(user.Id);
            }

            throw InvalidSession();
        }

        if (!session.IsActive(utcNow))
        {
            session.Revoke(SessionRevocationReasonEnum.Expired, utcNow);
            throw InvalidSession();
        }

        if (!user.IsActive)
        {
            user.RevokeAllSessions(SessionRevocationReasonEnum.AccountInactive, utcNow);
            throw InvalidSession();
        }

        return new ConsumedSession(user, session);
    }

    public async Task EndSession(string refreshTokenHash, DateTime utcNow, CancellationToken cancellationToken)
    {
        User user = await userRepository.GetBySessionTokenHashAsync(refreshTokenHash, utcNow, cancellationToken);

        user?.FindSession(refreshTokenHash).Revoke(SessionRevocationReasonEnum.Logout, utcNow);
    }

    public async Task EndAllSessions(Guid userId, DateTime utcNow, CancellationToken cancellationToken)
    {
        // Not GetAsync: RevokeAllSessions only reaches the sessions that were loaded.
        User user = await userRepository.GetWithActiveSessionsAsync(userId, utcNow, cancellationToken);

        user?.RevokeAllSessions(SessionRevocationReasonEnum.LogoutEverywhere, utcNow);
    }

    public async Task<ExternalSignInResult> ExternalSignIn(ExternalLoginCommand command, CancellationToken cancellationToken)
    {
        // Returning user: the provider id is the only stable key, e-mail and login may have changed there.
        User user = await userRepository.GetByIdentityAsync(command.Provider, command.ProviderUserId, cancellationToken);
        if (user is not null)
        {
            EnsureCanSignIn(user);

            UserIdentity identity = user.FindIdentity(command.Provider, command.ProviderUserId);
            identity.UpdateProviderProfile(command.Email, command.Username, command.AvatarUrl);
            identity.RegisterLogin();
            user.RegisterLogin();
            return new ExternalSignInResult(user, LinkedToExistingAccount: false);
        }

        // From here on the e-mail decides which account this is, so it must be one the provider confirmed.
        if (string.IsNullOrWhiteSpace(command.Email) || !command.EmailVerified)
            throw new UnauthorizedAccessException("The provider did not confirm an e-mail address.");

        user = await userRepository.GetByEmailAsync(User.NormalizeEmail(command.Email), cancellationToken);

        // Linking needs the address confirmed on both sides. An unconfirmed local account may have been
        // registered by someone else with the victim's address, waiting for this exact link.
        if (user is not null && !user.EmailVerified)
            throw new ExternalAccountConflictException();

        // An administrator's access must not ride on a third-party account (compromise that one and
        // the whole admin area goes with it). They sign in with their password.
        if (user is not null && user.Role == UserRoleEnum.Admin)
            throw new ExternalAccountConflictException("An administrator account cannot be linked to an external provider.");

        bool linkedToExistingAccount = user is not null;
        user ??= await CreateExternalUser(command, cancellationToken);
        EnsureCanSignIn(user);

        user.LinkIdentity(command.Provider, command.ProviderUserId, command.Email, command.Username, command.AvatarUrl)
            .RegisterLogin();
        user.RegisterLogin();
        return new ExternalSignInResult(user, linkedToExistingAccount);
    }

    /// <summary>
    /// Account for someone arriving through a provider: no password (they sign in there) and the
    /// e-mail already confirmed, since the provider vouched for it.
    /// </summary>
    private async Task<User> CreateExternalUser(ExternalLoginCommand command, CancellationToken cancellationToken)
    {
        string username = await GenerateUniqueUsername(command.Username ?? command.Email.Split('@')[0], cancellationToken);

        // A provider name is free text (emoji, brackets...). Falling back to the username keeps the sign-in
        // working; '_' becomes a space because display names don't allow it.
        string displayName = User.IsValidDisplayName(command.DisplayName)
            ? command.DisplayName
            : username.Replace('_', ' ');

        User user = new(username, displayName, command.Email, passwordHash: null, UserRoleEnum.User);
        user.VerifyEmail();

        // Safe to overwrite the whole profile: the account was just created, every other field is empty.
        string githubUrl = command.Provider == AuthProviderEnum.GitHub ? command.ProfileUrl : null;
        user.UpdateProfile(user.DisplayName, command.AvatarUrl, bio: null, websiteUrl: null, githubUrl, linkedinUrl: null);

        await userRepository.InsertAsync(user, cancellationToken);
        return user;
    }

    /// <summary>
    /// A valid username built from <paramref name="seed"/>, with a random numeric suffix while the
    /// name is taken. Two concurrent sign-ins may still pick the same one; the unique index rejects
    /// the second commit.
    /// </summary>
    private async Task<string> GenerateUniqueUsername(string seed, CancellationToken cancellationToken)
    {
        string baseName = User.ToUsernameCandidate(seed, UsernameSuffixDigits) ?? "user";

        string candidate = baseName;
        for (int attempt = 0; attempt < MaxUsernameAttempts; attempt++)
        {
            if (await userRepository.GetByUsernameAsync(candidate, cancellationToken) is null)
                return candidate;

            candidate = $"{baseName}{RandomNumberGenerator.GetInt32(1000, 10000)}";
        }

        throw new BusinessRuleException("Could not generate a unique username.");
    }

    private static void EnsureCanSignIn(User user)
    {
        if (!user.IsActive)
            throw new UnauthorizedAccessException("The account is not active.");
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

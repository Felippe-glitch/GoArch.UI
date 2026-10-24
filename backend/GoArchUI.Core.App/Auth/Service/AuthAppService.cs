using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Auth.DataTransfer.Request;
using GoArchUI.Core.App.Auth.Model;
using GoArchUI.Core.App.Auth.Service.Interface;
using GoArchUI.Core.App.Auth.Settings;
using GoArchUI.Core.App.Auth.Tokens;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.Common.Email;
using GoArchUI.Core.App.Common.Settings;
using GoArchUI.Core.App.Users.Email;
using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
using GoArchUI.Core.Domain.Users.Service;
using GoArchUI.Core.Domain.UserSessions.Entity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GoArchUI.Core.App.Auth.Service;

/// <summary>
/// Authentication use cases. The rules (credentials, lockout, session reuse and expiry) live in
/// <see cref="IUserService"/>; this class owns the transaction, issues the tokens and logs incidents.
/// </summary>
public class AuthAppService(
    IUserService userService,
    IAccessTokenService accessTokenService,
    IUnitOfWork unitOfWork,
    IEmailQueue emailQueue,
    JwtSettings jwtSettings,
    IOptions<LockoutSettings> lockoutOptions,
    IOptions<FrontendSettings> frontendOptions,
    TimeProvider timeProvider,
    ILogger<AuthAppService> logger) : IAuthAppService
{
    private readonly LockoutSettings _lockout = lockoutOptions.Value;
    private readonly FrontendSettings _frontend = frontendOptions.Value;

    public async Task<AuthResult> LoginAsync(LoginRequest request, string trustedDeviceToken, ClientInfo client, CancellationToken cancellationToken)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        // A wrong password is counted by Authenticate itself (atomically, in the database), so a
        // rejection has nothing left to commit.
        AuthenticationResult authentication = await userService.Authenticate(
            request.Login,
            request.Password,
            string.IsNullOrEmpty(trustedDeviceToken) ? null : OpaqueToken.Hash(trustedDeviceToken),
            _lockout.LockoutAttempts,
            TimeSpan.FromMinutes(_lockout.LockoutMinutes),
            now,
            cancellationToken);

        User user = authentication.User;

        // The password was just proven from this browser: from now on its failed logins count apart
        // from strangers', so someone guessing elsewhere can't lock its owner out. Same commit as the session.
        DeviceTrust newDevice = null;
        if (authentication.TrustedDevice is null)
        {
            string deviceToken = OpaqueToken.Generate();
            DateTime deviceExpiresAt = now.AddDays(_lockout.TrustedDeviceDays);
            user.TrustDevice(OpaqueToken.Hash(deviceToken), deviceExpiresAt, now);
            newDevice = new DeviceTrust(deviceToken, deviceExpiresAt);
        }

        return await IssueTokensAsync(user, client, now, rotating: null, newDevice, cancellationToken);
    }

    public async Task<AuthResult> RefreshAsync(string refreshToken, ClientInfo client, CancellationToken cancellationToken)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;
        ConsumedSession consumed;

        try
        {
            consumed = await ConsumeSessionAsync(OpaqueToken.Hash(refreshToken), now, cancellationToken);
        }
        catch (RefreshTokenReuseException ex)
        {
            logger.LogWarning("Refresh token reuse detected for user {UserId}; all sessions revoked.", ex.UserId);
            throw;
        }

        try
        {
            return await IssueTokensAsync(consumed.User, client, now, consumed.Session, newDevice: null, cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Another request revoked this session first (a parallel refresh with the same token, or a
            // logout). Only one of them may get the replacement session; this one gets the same 401
            // as any spent token. Not escalated to reuse: two tabs refreshing at once look the same.
            logger.LogWarning("Concurrent refresh with the same token for user {UserId}; this one was refused.", consumed.User.Id);
            throw new UnauthorizedAccessException("Invalid or expired session.");
        }
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        await userService.EndSession(OpaqueToken.Hash(refreshToken), timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task LogoutAllAsync(Guid userId, CancellationToken cancellationToken)
    {
        await userService.EndAllSessions(userId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task<AuthResult> ExternalLoginAsync(ExternalLoginInfo info, ClientInfo client, CancellationToken cancellationToken)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        // No CommitEvenIfRejectedAsync: a rejected external sign-in leaves nothing worth saving.
        ExternalSignInResult signIn = await userService.ExternalSignIn(new ExternalLoginCommand
        {
            Provider = info.Provider,
            ProviderUserId = info.ProviderUserId,
            Email = info.Email,
            EmailVerified = info.EmailVerified,
            Username = info.Username,
            DisplayName = info.DisplayName,
            AvatarUrl = info.AvatarUrl,
            ProfileUrl = info.ProfileUrl,
        }, cancellationToken);

        // That provider account now opens an account that existed before it: the owner must know, in
        // case it isn't theirs. Queued in the same commit as the link.
        if (signIn.LinkedToExistingAccount)
            emailQueue.Enqueue(AccountEmails.ExternalAccountLinked(signIn.User, info.Provider.ToString(), _frontend.Url("/login")));

        // Same commit saves the new account or link, the identity login, the e-mail and the session.
        return await IssueTokensAsync(signIn.User, client, now, rotating: null, newDevice: null, cancellationToken);
    }

    /// <summary>
    /// The session check, whose rejections are committed. One of them, a reused token revoking every
    /// session, may collide with another request saving one of those sessions; the whole commit is
    /// then refused. That revocation must not be lost, so the check runs once more on fresh data.
    /// </summary>
    private async Task<ConsumedSession> ConsumeSessionAsync(string refreshTokenHash, DateTime now, CancellationToken cancellationToken)
    {
        TimeSpan gracePeriod = TimeSpan.FromSeconds(jwtSettings.RotationGraceSeconds);

        try
        {
            return await CommitEvenIfRejectedAsync(
                () => userService.ConsumeSession(refreshTokenHash, now, gracePeriod, cancellationToken), cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            unitOfWork.Discard();
            return await CommitEvenIfRejectedAsync(
                () => userService.ConsumeSession(refreshTokenHash, now, gracePeriod, cancellationToken), cancellationToken);
        }
    }

    /// <summary>
    /// Runs a domain check that may reject the request after changing the user (sessions revoked).
    /// Those changes must outlive the rejection, so they are committed before the exception propagates.
    /// </summary>
    private async Task<T> CommitEvenIfRejectedAsync<T>(Func<Task<T>> check, CancellationToken cancellationToken)
    {
        try
        {
            return await check();
        }
        catch (UnauthorizedAccessException)
        {
            await unitOfWork.CommitAsync(cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// Starts a login's first session, or rotates <c>rotating</c> (the session being refreshed), and
    /// signs the access token for it.
    /// </summary>
    private async Task<AuthResult> IssueTokensAsync(
        User user,
        ClientInfo client,
        DateTime now,
        UserSession rotating,
        DeviceTrust newDevice,
        CancellationToken cancellationToken)
    {
        string refreshToken = OpaqueToken.Generate();
        string refreshTokenHash = OpaqueToken.Hash(refreshToken);
        DateTime refreshExpiresAt = now.AddDays(jwtSettings.RefreshExpirationDays);

        // A rotation keeps the login's absolute expiration: refreshing forever never extends it.
        UserSession session = rotating is null
            ? user.StartSession(refreshTokenHash, refreshExpiresAt, now, client.IpAddress, client.UserAgent,
                absoluteExpiresAt: now.AddDays(jwtSettings.SessionMaxLifetimeDays))
            : user.RotateSession(rotating, refreshTokenHash, refreshExpiresAt, now, client.IpAddress, client.UserAgent);

        await unitOfWork.CommitAsync(cancellationToken);

        return new AuthResult(accessTokenService.Create(user, session.FamilyId), refreshToken, session.ExpiresAt, newDevice);
    }
}

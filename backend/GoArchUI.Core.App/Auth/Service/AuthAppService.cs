using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Auth.DataTransfer.Request;
using GoArchUI.Core.App.Auth.Model;
using GoArchUI.Core.App.Auth.Service.Interface;
using GoArchUI.Core.App.Auth.Settings;
using GoArchUI.Core.App.Auth.Tokens;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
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
    JwtSettings jwtSettings,
    IOptions<LockoutSettings> lockoutOptions,
    TimeProvider timeProvider,
    ILogger<AuthAppService> logger) : IAuthAppService
{
    private readonly LockoutSettings _lockout = lockoutOptions.Value;

    public async Task<AuthResult> LoginAsync(LoginRequest request, ClientInfo client, CancellationToken cancellationToken)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        // A wrong password is counted by Authenticate itself (atomically, in the database), so a
        // rejection has nothing left to commit.
        User user = await userService.Authenticate(
            request.Login,
            request.Password,
            _lockout.LockoutAttempts,
            TimeSpan.FromMinutes(_lockout.LockoutMinutes),
            now,
            cancellationToken);

        return await IssueTokensAsync(user, client, now, cancellationToken);
    }

    public async Task<AuthResult> RefreshAsync(string refreshToken, ClientInfo client, CancellationToken cancellationToken)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;
        User user;

        try
        {
            user = await ConsumeSessionAsync(OpaqueToken.Hash(refreshToken), now, cancellationToken);
        }
        catch (RefreshTokenReuseException ex)
        {
            logger.LogWarning("Refresh token reuse detected for user {UserId}; all sessions revoked.", ex.UserId);
            throw;
        }

        try
        {
            return await IssueTokensAsync(user, client, now, cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Another request revoked this session first (a parallel refresh with the same token, or a
            // logout). Only one of them may get the replacement session; this one gets the same 401
            // as any spent token. Not escalated to reuse: two tabs refreshing at once look the same.
            logger.LogWarning("Concurrent refresh with the same token for user {UserId}; this one was refused.", user.Id);
            throw new UnauthorizedAccessException("Invalid or expired session.");
        }
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        await userService.EndSession(OpaqueToken.Hash(refreshToken), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task LogoutAllAsync(Guid userId, CancellationToken cancellationToken)
    {
        await userService.EndAllSessions(userId, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task<AuthResult> ExternalLoginAsync(ExternalLoginInfo info, ClientInfo client, CancellationToken cancellationToken)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        // No CommitEvenIfRejectedAsync: a rejected external sign-in leaves nothing worth saving.
        User user = await userService.ExternalSignIn(new ExternalLoginCommand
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

        // Same commit saves the new account or link, the identity login and the session.
        return await IssueTokensAsync(user, client, now, cancellationToken);
    }

    /// <summary>
    /// The session check, whose rejections are committed. One of them, a reused token revoking every
    /// session, may collide with another request saving one of those sessions; the whole commit is
    /// then refused. That revocation must not be lost, so the check runs once more on fresh data.
    /// </summary>
    private async Task<User> ConsumeSessionAsync(string refreshTokenHash, DateTime now, CancellationToken cancellationToken)
    {
        try
        {
            return await CommitEvenIfRejectedAsync(
                () => userService.ConsumeSession(refreshTokenHash, now, cancellationToken), cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            unitOfWork.Discard();
            return await CommitEvenIfRejectedAsync(
                () => userService.ConsumeSession(refreshTokenHash, now, cancellationToken), cancellationToken);
        }
    }

    /// <summary>
    /// Runs a domain check that may reject the request after changing the user (sessions revoked).
    /// Those changes must outlive the rejection, so they are committed before the exception propagates.
    /// </summary>
    private async Task<User> CommitEvenIfRejectedAsync(Func<Task<User>> check, CancellationToken cancellationToken)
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

    private async Task<AuthResult> IssueTokensAsync(User user, ClientInfo client, DateTime now, CancellationToken cancellationToken)
    {
        string refreshToken = OpaqueToken.Generate();
        DateTime refreshExpiresAt = now.AddDays(jwtSettings.RefreshExpirationDays);

        user.StartSession(OpaqueToken.Hash(refreshToken), refreshExpiresAt, now, client.IpAddress, client.UserAgent);

        await unitOfWork.CommitAsync(cancellationToken);

        return new AuthResult(accessTokenService.Create(user), refreshToken, refreshExpiresAt);
    }
}

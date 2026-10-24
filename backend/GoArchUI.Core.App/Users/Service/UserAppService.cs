using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Auth.Tokens;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.Common.Email;
using GoArchUI.Core.App.Common.Settings;
using GoArchUI.Core.App.Users.DataTransfer.Request;
using GoArchUI.Core.App.Users.DataTransfer.Response;
using GoArchUI.Core.App.Users.Email;
using GoArchUI.Core.App.Users.Service.Interface;
using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
using GoArchUI.Core.Domain.Users.Repository;
using GoArchUI.Core.Domain.Users.Repository.Filters;
using GoArchUI.Core.Domain.Users.Service;
using MapsterMapper;
using Microsoft.Extensions.Options;

namespace GoArchUI.Core.App.Users.Service;

/// <summary>
/// User use cases: maps requests to domain commands, delegates the rules to <see cref="IUserService"/>
/// and owns the transaction — the domain service never commits.
/// </summary>
public class UserAppService(
    IUserService userService,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IEmailQueue emailQueue,
    IOptions<FrontendSettings> frontendOptions,
    TimeProvider timeProvider) : IUserAppService
{
    private static readonly TimeSpan EmailVerificationLifetime = TimeSpan.FromHours(24);

    private readonly FrontendSettings _frontend = frontendOptions.Value;

    public async Task RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        RegistrationResult result = await userService.Register(mapper.Map<RegisterUserCommand>(request), cancellationToken);

        // Both branches queue exactly one e-mail, and only the recipient sees which one it got.
        if (result.IsNewAccount)
            QueueEmailConfirmation(result.User);
        else
            emailQueue.Enqueue(AccountEmails.AccountAlreadyExists(result.User, _frontend.Url("/login")));

        // One commit: the account, its verification token and the queued e-mail, or none of them.
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        await userService.VerifyEmail(OpaqueToken.Hash(request.Token), timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    private void QueueEmailConfirmation(User user)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        // Same scheme as refresh tokens: the plain token only travels in the link, the hash is stored.
        string token = OpaqueToken.Generate();
        user.IssueEmailVerificationToken(OpaqueToken.Hash(token), now.Add(EmailVerificationLifetime), now);

        string confirmUrl = _frontend.Url($"/verify-email?token={token}");
        emailQueue.Enqueue(AccountEmails.ConfirmEmail(user, confirmUrl, EmailVerificationLifetime));
    }

    public async Task<UserResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        User user = await userService.Validate(id, cancellationToken);

        return mapper.Map<UserResponse>(user);
    }

    public async Task<PaginatedResponse<UserResponse>> ListAsync(ListUsersRequest request, CancellationToken cancellationToken)
    {
        PaginatedResult<User> result = await userRepository.FilterAsync(
            mapper.Map<ListUsersFilter>(request),
            request.Page,
            request.PageSize,
            request.SortBy,
            request.SortDirection,
            cancellationToken);

        return mapper.Map<PaginatedResponse<UserResponse>>(result);
    }

    public async Task<UserResponse> EditAsync(Guid id, EditUserRequest request, CancellationToken cancellationToken)
    {
        User user = await userService.Edit(id, mapper.Map<EditUserCommand>(request), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<UserResponse>(user);
    }

    public async Task ChangePasswordAsync(Guid id, ChangePasswordRequest request, Guid? keepSessionFamilyId, CancellationToken cancellationToken)
    {
        await userService.ChangePassword(
            id,
            mapper.Map<ChangePasswordCommand>(request),
            keepSessionFamilyId,
            timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task ChangeStatusAsync(Guid id, ChangeUserStatusRequest request, Guid actorId, CancellationToken cancellationToken)
    {
        await userService.ChangeStatus(
            id,
            request.Status ?? throw new ArgumentException("Status is required."),
            actorId,
            timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}

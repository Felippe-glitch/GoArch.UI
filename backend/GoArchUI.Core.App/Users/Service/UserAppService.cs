using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.Users.DataTransfer.Request;
using GoArchUI.Core.App.Users.DataTransfer.Response;
using GoArchUI.Core.App.Users.Service.Interface;
using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
using GoArchUI.Core.Domain.Users.Repository;
using GoArchUI.Core.Domain.Users.Repository.Filters;
using MapsterMapper;

namespace GoArchUI.Core.App.Users.Service;

/// <summary>
/// User use cases: maps requests to domain commands, delegates the rules to <see cref="IUserService"/>
/// and owns the transaction — the domain service never commits.
/// </summary>
public class UserAppService(
    IUserService userService,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IMapper mapper) : IUserAppService
{
    public async Task<UserResponse> RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        User user = await userService.Register(mapper.Map<RegisterUserCommand>(request), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<UserResponse>(user);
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

    public async Task ChangePasswordAsync(Guid id, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await userService.ChangePassword(id, mapper.Map<ChangePasswordCommand>(request), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task ChangeStatusAsync(Guid id, ChangeUserStatusRequest request, Guid actorId, CancellationToken cancellationToken)
    {
        await userService.ChangeStatus(
            id,
            request.Status ?? throw new ArgumentException("Status is required."),
            actorId,
            cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}

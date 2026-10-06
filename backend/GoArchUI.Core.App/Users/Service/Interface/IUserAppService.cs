using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Users.DataTransfer.Request;
using GoArchUI.Core.App.Users.DataTransfer.Response;
using GoArchUI.Core.CrossCutting.Pagination;

namespace GoArchUI.Core.App.Users.Service.Interface;

public interface IUserAppService
{
    /// <summary>Returns nothing on purpose: the caller must answer the same whether or not the e-mail was taken.</summary>
    Task RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken);
    Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken);
    Task<UserResponse> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<PaginatedResponse<UserResponse>> ListAsync(ListUsersRequest request, CancellationToken cancellationToken);
    Task<UserResponse> EditAsync(Guid id, EditUserRequest request, CancellationToken cancellationToken);
    Task ChangePasswordAsync(Guid id, ChangePasswordRequest request, CancellationToken cancellationToken);
    Task ChangeStatusAsync(Guid id, ChangeUserStatusRequest request, Guid actorId, CancellationToken cancellationToken);
}

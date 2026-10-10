using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Auth.DataTransfer.Request;
using GoArchUI.Core.App.Auth.Model;

namespace GoArchUI.Core.App.Auth.Service.Interface;

public interface IAuthAppService
{
    Task<AuthResult> LoginAsync(LoginRequest request, ClientInfo client, CancellationToken cancellationToken);
    Task<AuthResult> RefreshAsync(string refreshToken, ClientInfo client, CancellationToken cancellationToken);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
    Task LogoutAllAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Opens a session for someone a provider just authenticated, finding, linking or creating
    /// their account. The resulting session is the same as a password login's.
    /// </summary>
    Task<AuthResult> ExternalLoginAsync(ExternalLoginInfo info, ClientInfo client, CancellationToken cancellationToken);
}

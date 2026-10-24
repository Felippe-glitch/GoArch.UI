using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Auth.DataTransfer.Request;
using GoArchUI.Core.App.Auth.Model;

namespace GoArchUI.Core.App.Auth.Service.Interface;

public interface IAuthAppService
{
    /// <summary>Password login. <c>trustedDeviceToken</c> is the device cookie, if the browser sent one (null otherwise).</summary>
    Task<AuthResult> LoginAsync(LoginRequest request, string trustedDeviceToken, ClientInfo client, CancellationToken cancellationToken);
    Task<AuthResult> RefreshAsync(string refreshToken, ClientInfo client, CancellationToken cancellationToken);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
    Task LogoutAllAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Opens a session for someone a provider just authenticated, finding, linking or creating
    /// their account. The resulting session is the same as a password login's.
    /// </summary>
    Task<AuthResult> ExternalLoginAsync(ExternalLoginInfo info, ClientInfo client, CancellationToken cancellationToken);
}

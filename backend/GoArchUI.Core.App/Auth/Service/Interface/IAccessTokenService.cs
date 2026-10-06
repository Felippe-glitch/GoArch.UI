using GoArchUI.Core.App.Auth.Tokens;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.App.Auth.Service.Interface;

public interface IAccessTokenService
{
    /// <summary>Issues a short-lived access token identifying <paramref name="user"/>.</summary>
    AccessToken Create(User user);
}

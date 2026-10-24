using System;
using GoArchUI.Core.App.Auth.Tokens;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.App.Auth.Service.Interface;

public interface IAccessTokenService
{
    /// <summary>
    /// Issues a short-lived access token identifying <paramref name="user"/> and the session family
    /// (the login) it belongs to, so a request can tell which device it comes from.
    /// </summary>
    AccessToken Create(User user, Guid sessionFamilyId);
}

using System;
using GoArchUI.Core.App.Auth.Tokens;

namespace GoArchUI.Core.App.Auth.Model;

/// <summary>
/// Internal outcome of a login or refresh. Never serialized as-is: the API sends the access token
/// in the body and the refresh token only in an HttpOnly cookie, out of reach of page scripts.
/// </summary>
public sealed record AuthResult(AccessToken AccessToken, string RefreshToken, DateTime RefreshExpiresAt);

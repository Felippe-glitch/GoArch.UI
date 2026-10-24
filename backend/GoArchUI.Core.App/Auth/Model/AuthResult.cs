using System;
using GoArchUI.Core.App.Auth.Tokens;

namespace GoArchUI.Core.App.Auth.Model;

/// <summary>
/// Internal outcome of a login or refresh. Never serialized as-is: the API sends the access token
/// in the body and the refresh token only in an HttpOnly cookie, out of reach of page scripts.
/// <c>NewTrustedDevice</c> is set when a password login came from a browser not trusted yet: the
/// API hands it the device cookie.
/// </summary>
public sealed record AuthResult(AccessToken AccessToken, string RefreshToken, DateTime RefreshExpiresAt, DeviceTrust NewTrustedDevice = null);

/// <summary>The device cookie's value (the plain token; only its hash is stored) and when the trust ends.</summary>
public sealed record DeviceTrust(string Token, DateTime ExpiresAt);

using System;

namespace GoArchUI.Core.App.Auth;

/// <summary>A signed access token (JWT) and the instant it stops being accepted.</summary>
public sealed record AccessToken(string Token, DateTime ExpiresAt);

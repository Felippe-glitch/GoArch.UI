using System;

namespace GoArchUI.Core.App.Auth.DataTransfer.Response;

/// <summary>Access token for the <c>Authorization: Bearer</c> header. The refresh token travels only in a cookie.</summary>
public record AccessTokenResponse
{
    public string AccessToken { get; init; } = string.Empty;
    /// <summary>UTC instant after which the token is rejected; refresh shortly before it.</summary>
    public DateTime ExpiresAt { get; init; }
    public string TokenType { get; init; } = "Bearer";
}

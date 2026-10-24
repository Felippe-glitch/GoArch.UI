using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using GoArchUI.Core.App.Auth.Service.Interface;
using GoArchUI.Core.App.Auth.Settings;
using GoArchUI.Core.App.Auth.Tokens;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.App.Auth.Service;

/// <summary>
/// Signs access tokens with HS256 and the <c>Jwt:Key</c>. Claims mirror what JwtConfig validates:
/// <c>name</c> and <c>role</c> are its NameClaimType/RoleClaimType, <c>sub</c> is read by GetUserId
/// and <c>sid</c> (the session family) by GetSessionFamilyId.
/// Stateless (settings, clock and handler only), so it is registered as a singleton.
/// </summary>
public class JwtAccessTokenService(JwtSettings settings, TimeProvider timeProvider) : IAccessTokenService
{
    private readonly JsonWebTokenHandler _handler = new();
    private readonly SigningCredentials _credentials = new(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)),
        SecurityAlgorithms.HmacSha256);

    public AccessToken Create(User user, Guid sessionFamilyId)
    {
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;
        DateTime expiresAt = now.AddMinutes(settings.ExpirationMinutes);

        SecurityTokenDescriptor descriptor = new()
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = _credentials,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
                [JwtRegisteredClaimNames.Sid] = sessionFamilyId.ToString(),
                ["name"] = user.Username,
                ["role"] = user.Role.ToString(),
            },
        };

        return new AccessToken(_handler.CreateToken(descriptor), expiresAt);
    }
}

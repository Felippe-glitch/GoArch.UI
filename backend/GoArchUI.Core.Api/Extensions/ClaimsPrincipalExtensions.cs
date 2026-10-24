using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace GoArchUI.Core.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Id of the authenticated user, from the <c>sub</c> claim. Relies on
    /// <c>MapInboundClaims = false</c> (JwtConfig), which keeps <c>sub</c> under its own name.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        string? value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(value, out Guid id)
            ? id
            : throw new UnauthorizedAccessException("The access token does not identify a user.");
    }

    /// <summary>
    /// The session family (login) the access token was issued for, from the <c>sid</c> claim. Null for
    /// tokens issued before the claim existed.
    /// </summary>
    public static Guid? GetSessionFamilyId(this ClaimsPrincipal principal)
        => Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sid), out Guid id) ? id : null;
}

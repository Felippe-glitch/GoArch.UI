using Microsoft.AspNetCore.Authorization;

using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.IoC.Config.Auth;

/// <summary>
/// Authorization policies, one per role, named after it: <c>[Authorize(Policy = RolePolicies.RequireAdminRole)]</c>.
/// The role comes from the access token's <c>role</c> claim (RoleClaimType in JwtConfig).
/// </summary>
public static class RolePolicies
{
    public const string RequireAdminRole = nameof(RequireAdminRole);

    public static void AddRolePolicies(this AuthorizationOptions options)
    {
        options.AddPolicy(RequireAdminRole, policy => policy
            .RequireAuthenticatedUser()
            .RequireRole(nameof(UserRoleEnum.Admin)));
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using GoArchUI.Core.Api.Config;
using GoArchUI.Core.Api.Extensions;
using GoArchUI.Core.App.Users.DataTransfer.Request;
using GoArchUI.Core.App.Users.DataTransfer.Response;
using GoArchUI.Core.App.Users.Service.Interface;
using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Api.Users;

[ApiController]
[Route("api/users")]
[Produces("application/json")]
public class UserController(IUserAppService userAppService) : ControllerBase
{
    private const string AdminRole = nameof(UserRoleEnum.Admin);

    /// <summary>Creates a new account with the <c>User</c> role and e-mails a confirmation link.</summary>
    /// <remarks>
    /// Always answers 202, whether or not the e-mail already had an account, so the endpoint cannot
    /// be used to find out who is registered; the owner of a taken address gets a notice instead.
    /// The account can sign in once the e-mail is confirmed.
    /// </remarks>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitConfig.AuthPolicyName)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Register(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        await userAppService.RegisterAsync(request, cancellationToken);
        return Accepted();
    }

    /// <summary>Confirms an e-mail address with the token from the confirmation link.</summary>
    [HttpPost("verify-email")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitConfig.AuthPolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        await userAppService.VerifyEmailAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Returns the authenticated user.</summary>
    [HttpGet("me")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> GetMe(CancellationToken cancellationToken)
        => Ok(await userAppService.GetAsync(User.GetUserId(), cancellationToken));

    /// <summary>Updates the authenticated user's public profile.</summary>
    [HttpPut("me")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> EditMe(EditUserRequest request, CancellationToken cancellationToken)
        => Ok(await userAppService.EditAsync(User.GetUserId(), request, cancellationToken));

    /// <summary>Changes the authenticated user's password.</summary>
    /// <remarks>Ends every other session (this device stays signed in) and stops trusting every device.</remarks>
    [HttpPut("me/password")]
    // Same budget as login: a stolen access token must not buy unlimited guesses at the current password.
    [EnableRateLimiting(RateLimitConfig.AuthPolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ChangeMyPassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await userAppService.ChangePasswordAsync(User.GetUserId(), request, User.GetSessionFamilyId(), cancellationToken);
        return NoContent();
    }

    /// <summary>Lists users, paginated and optionally filtered by status and role.</summary>
    [HttpGet]
    [Authorize(Roles = AdminRole)]
    [ProducesResponseType<PaginatedResponse<UserResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PaginatedResponse<UserResponse>>> List([FromQuery] ListUsersRequest request, CancellationToken cancellationToken)
        => Ok(await userAppService.ListAsync(request, cancellationToken));

    /// <summary>Returns a user by id.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AdminRole)]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponse>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await userAppService.GetAsync(id, cancellationToken));

    /// <summary>Activates, suspends, deactivates or deletes another user.</summary>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = AdminRole)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ChangeStatus(Guid id, ChangeUserStatusRequest request, CancellationToken cancellationToken)
    {
        await userAppService.ChangeStatusAsync(id, request, User.GetUserId(), cancellationToken);
        return NoContent();
    }
}

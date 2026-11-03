using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using GoArchUI.Core.Api.Config;
using GoArchUI.Core.Api.Extensions;
using GoArchUI.Core.App.Components.DataTransfer.Request;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.App.Components.Service.Interface;
using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.IoC.Config.Auth;

namespace GoArchUI.Core.Api.Components;

/// <summary>The moderation queue. Nobody approves or rejects their own component.</summary>
[ApiController]
[Route("api/moderation/components")]
[Produces("application/json")]
[Authorize(Policy = RolePolicies.RequireAdminRole)]
public class ComponentModerationController(IComponentAppService componentAppService) : ControllerBase
{
    /// <summary>Lists the components waiting for review, oldest submission first, with each author's account status.</summary>
    [HttpGet]
    [ProducesResponseType<PaginatedResponse<ModerationQueueItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PaginatedResponse<ModerationQueueItemResponse>>> ListQueue([FromQuery] ListModerationQueueRequest request, CancellationToken cancellationToken)
        => Ok(await componentAppService.ListPendingReviewAsync(request, cancellationToken));

    /// <summary>Returns a component in any status, files included, for review.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ModerationComponentDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ModerationComponentDetailsResponse>> Get(Guid id, CancellationToken cancellationToken)
        => Ok(await componentAppService.GetForModerationAsync(id, cancellationToken));

    /// <summary>Publishes a component waiting for review.</summary>
    /// <remarks>422 for the moderator's own component or one not waiting for review.</remarks>
    [HttpPost("{id:guid}/approve")]
    [EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
    [ProducesResponseType<ComponentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentResponse>> Approve(Guid id, CancellationToken cancellationToken)
        => Ok(await componentAppService.ApproveAsync(id, User.GetUserId(), cancellationToken));

    /// <summary>Sends a component waiting for review back to its author, with the reason.</summary>
    /// <remarks>The note is required (3 to 1000 characters). 422 for the moderator's own component or one not waiting for review.</remarks>
    [HttpPost("{id:guid}/reject")]
    [EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
    [ProducesResponseType<ComponentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentResponse>> Reject(Guid id, RejectComponentRequest request, CancellationToken cancellationToken)
        => Ok(await componentAppService.RejectAsync(id, User.GetUserId(), request, cancellationToken));
}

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

/// <summary>
/// The public catalog and the author's own components. An author only sees and changes their own:
/// anyone else's component answers 404, never 403. Any change to a published component takes it off
/// the catalog (back to DRAFT) until a new approval; the responses carry the current status.
/// </summary>
[ApiController]
[Route("api")]
[Produces("application/json")]
public class ComponentController(IComponentAppService componentAppService, IAuthorizationService authorizationService) : ControllerBase
{
    /// <summary>Lists published components, newest publication first.</summary>
    /// <remarks>Filters combine: part of the title, a technology slug and tag slugs (<c>tags=a&amp;tags=b</c>, all required).</remarks>
    [HttpGet("components")]
    [AllowAnonymous]
    [ProducesResponseType<PaginatedResponse<ComponentListItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<PaginatedResponse<ComponentListItemResponse>>> ListPublished([FromQuery] ListComponentsRequest request, CancellationToken cancellationToken)
        => Ok(await componentAppService.ListPublishedAsync(request, cancellationToken));

    /// <summary>Lists one author's published components, newest publication first.</summary>
    /// <remarks>404 when the author does not exist or is suspended or deleted. The username ignores case.</remarks>
    [HttpGet("users/{username}/components")]
    [AllowAnonymous]
    [ProducesResponseType<PaginatedResponse<ComponentListItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<PaginatedResponse<ComponentListItemResponse>>> ListPublishedByAuthor(string username, [FromQuery] ListAuthorComponentsRequest request, CancellationToken cancellationToken)
        => Ok(await componentAppService.ListPublishedByAuthorAsync(username, request, cancellationToken));

    /// <summary>Returns the public page of a published component, files included.</summary>
    /// <remarks>The username ignores case. 404 when the component is not published or its author is suspended or deleted.</remarks>
    [HttpGet("users/{username}/components/{slug}")]
    [AllowAnonymous]
    [ProducesResponseType<ComponentDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentDetailsResponse>> GetPublished(string username, string slug, CancellationToken cancellationToken)
        => Ok(await componentAppService.GetPublishedBySlugAsync(username, slug, cancellationToken));

    /// <summary>Lists the authenticated author's components in any status, most recently changed first.</summary>
    [HttpGet("me/components")]
    [Authorize]
    [ProducesResponseType<PaginatedResponse<ComponentListItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PaginatedResponse<ComponentListItemResponse>>> ListMine([FromQuery] ListAuthorComponentsRequest request, CancellationToken cancellationToken)
        => Ok(await componentAppService.ListByAuthorAsync(User.GetUserId(), request, cancellationToken));

    /// <summary>Returns one of the authenticated author's components with everything needed to edit it.</summary>
    [HttpGet("me/components/{id:guid}")]
    [Authorize]
    [ProducesResponseType<ComponentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComponentResponse>> GetMine(Guid id, CancellationToken cancellationToken)
        => Ok(await componentAppService.GetAsync(id, User.GetUserId(), cancellationToken));

    /// <summary>Creates a draft owned by the authenticated user.</summary>
    /// <remarks>422 when the author already has a component with the slug.</remarks>
    [HttpPost("components")]
    [Authorize]
    [EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
    [ProducesResponseType<ComponentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentResponse>> Create(CreateComponentRequest request, CancellationToken cancellationToken)
    {
        ComponentResponse component = await componentAppService.CreateAsync(User.GetUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(GetMine), new { id = component.Id }, component);
    }

    /// <summary>Changes the title, description or license. Only the fields sent change.</summary>
    /// <remarks>An empty description clears it. 422 while the component is waiting for review.</remarks>
    [HttpPatch("components/{id:guid}")]
    [Authorize]
    [EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
    [ProducesResponseType<ComponentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentResponse>> Edit(Guid id, EditComponentRequest request, CancellationToken cancellationToken)
        => Ok(await componentAppService.EditAsync(id, User.GetUserId(), request, cancellationToken));

    /// <summary>Deletes the component with everything under it. Authors delete their own; administrators any.</summary>
    [HttpDelete("components/{id:guid}")]
    [Authorize]
    [EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        bool isAdmin = (await authorizationService.AuthorizeAsync(User, RolePolicies.RequireAdminRole)).Succeeded;
        await componentAppService.DeleteAsync(id, User.GetUserId(), canDeleteAny: isAdmin, cancellationToken);
        return NoContent();
    }

    /// <summary>Replaces the tag set with existing tags, by id.</summary>
    /// <remarks>422 for unknown ids (listed in the message) or more than 10 tags.</remarks>
    [HttpPut("components/{id:guid}/tags")]
    [Authorize]
    [EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
    [ProducesResponseType<ComponentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentResponse>> SetTags(Guid id, SetComponentTagsRequest request, CancellationToken cancellationToken)
        => Ok(await componentAppService.SetTagsAsync(id, User.GetUserId(), request, cancellationToken));

    /// <summary>Sends a draft or rejected component to the moderation queue.</summary>
    /// <remarks>422 without a variant, or when a variant's entry file was not uploaded.</remarks>
    [HttpPost("components/{id:guid}/submit")]
    [Authorize]
    [EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
    [ProducesResponseType<ComponentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentResponse>> Submit(Guid id, CancellationToken cancellationToken)
        => Ok(await componentAppService.SubmitAsync(id, User.GetUserId(), cancellationToken));
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using GoArchUI.Core.Api.Config;
using GoArchUI.Core.Api.Extensions;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.App.ComponentVariants.DataTransfer.Request;
using GoArchUI.Core.App.ComponentVariants.DataTransfer.Response;
using GoArchUI.Core.App.ComponentVariants.Service.Interface;

namespace GoArchUI.Core.Api.ComponentVariants;

/// <summary>
/// The technologies a component is offered in, one variant each. Only the component's author; anyone
/// else's component answers 404. A published component goes back to DRAFT on any change: the
/// responses carry its current status. 422 while it is waiting for review.
/// </summary>
[ApiController]
[Route("api/components/{componentId:guid}/variants")]
[Produces("application/json")]
[Authorize]
[EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
public class ComponentVariantController(IComponentVariantAppService componentVariantAppService) : ControllerBase
{
    /// <summary>Adds the component in one more technology.</summary>
    /// <remarks>404 for an unknown technology; 422 for an inactive one or one the component already has.</remarks>
    [HttpPost]
    [ProducesResponseType<ComponentChangeResponse<ComponentVariantResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentChangeResponse<ComponentVariantResponse>>> Add(Guid componentId, AddComponentVariantRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await componentVariantAppService.AddAsync(componentId, User.GetUserId(), request, cancellationToken));

    /// <summary>Changes the framework version or the entry file. Only the fields sent change.</summary>
    [HttpPatch("{variantId:guid}")]
    [ProducesResponseType<ComponentChangeResponse<ComponentVariantResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentChangeResponse<ComponentVariantResponse>>> Edit(Guid componentId, Guid variantId, EditComponentVariantRequest request, CancellationToken cancellationToken)
        => Ok(await componentVariantAppService.EditAsync(componentId, variantId, User.GetUserId(), request, cancellationToken));

    /// <summary>Removes the variant with its files and previews.</summary>
    [HttpDelete("{variantId:guid}")]
    [ProducesResponseType<ComponentStateResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentStateResponse>> Remove(Guid componentId, Guid variantId, CancellationToken cancellationToken)
        => Ok(await componentVariantAppService.RemoveAsync(componentId, variantId, User.GetUserId(), cancellationToken));
}

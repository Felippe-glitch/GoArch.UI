using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using GoArchUI.Core.Api.Config;
using GoArchUI.Core.Api.Extensions;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Request;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Response;
using GoArchUI.Core.App.ComponentPreviews.Service.Interface;
using GoArchUI.Core.App.Components.DataTransfer.Response;

namespace GoArchUI.Core.Api.ComponentPreviews;

/// <summary>
/// The gallery of a variant: images and videos uploaded through <c>/api/uploads</c>, and embeds from
/// the configured hosts. At most 8. Only the component's author; anyone else's component answers 404.
/// A published component goes back to DRAFT on any change: the responses carry its current status.
/// </summary>
[ApiController]
[Route("api/components/{componentId:guid}/variants/{variantId:guid}/previews")]
[Produces("application/json")]
[Authorize]
[EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
public class ComponentPreviewController(IComponentPreviewAppService componentPreviewAppService) : ControllerBase
{
    /// <summary>Adds an uploaded image or video.</summary>
    /// <remarks>422 unless the file was confirmed, uploaded by the author and of the kind's type (image/* or video/*).</remarks>
    [HttpPost("media")]
    [ProducesResponseType<ComponentChangeResponse<ComponentPreviewResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentChangeResponse<ComponentPreviewResponse>>> AddMedia(Guid componentId, Guid variantId, AddMediaPreviewRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await componentPreviewAppService.AddMediaAsync(componentId, variantId, User.GetUserId(), request, cancellationToken));

    /// <summary>Adds an external embed.</summary>
    /// <remarks>400 unless an absolute https URL; 422 when its host is not one of the configured ones.</remarks>
    [HttpPost("embed")]
    [ProducesResponseType<ComponentChangeResponse<ComponentPreviewResponse>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentChangeResponse<ComponentPreviewResponse>>> AddEmbed(Guid componentId, Guid variantId, AddEmbedPreviewRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await componentPreviewAppService.AddEmbedAsync(componentId, variantId, User.GetUserId(), request, cancellationToken));

    /// <summary>Removes a preview. An uploaded file is left to the storage cleanup job.</summary>
    [HttpDelete("{previewId:guid}")]
    [ProducesResponseType<ComponentStateResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentStateResponse>> Remove(Guid componentId, Guid variantId, Guid previewId, CancellationToken cancellationToken)
        => Ok(await componentPreviewAppService.RemoveAsync(componentId, variantId, previewId, User.GetUserId(), cancellationToken));

    /// <summary>Sets the gallery order.</summary>
    /// <remarks>422 unless every preview id of the variant is sent exactly once.</remarks>
    [HttpPut("order")]
    [ProducesResponseType<ComponentStateResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentStateResponse>> Reorder(Guid componentId, Guid variantId, ReorderComponentPreviewsRequest request, CancellationToken cancellationToken)
        => Ok(await componentPreviewAppService.ReorderAsync(componentId, variantId, User.GetUserId(), request, cancellationToken));
}

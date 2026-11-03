using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using GoArchUI.Core.Api.Config;
using GoArchUI.Core.Api.Extensions;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Request;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Response;
using GoArchUI.Core.App.ComponentFiles.Service.Interface;
using GoArchUI.Core.App.Components.DataTransfer.Response;

namespace GoArchUI.Core.Api.ComponentFiles;

/// <summary>
/// Source files of a variant, addressed by path (in the body or the query, since paths have slashes).
/// Only the component's author; anyone else's component answers 404. A published component goes back
/// to DRAFT on any change: the responses carry its current status.
/// </summary>
[ApiController]
[Route("api/components/{componentId:guid}/variants/{variantId:guid}/files")]
[Produces("application/json")]
[Authorize]
[EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
public class ComponentFileController(IComponentFileAppService componentFileAppService) : ControllerBase
{
    /// <summary>Creates the file, or replaces the one already at the path.</summary>
    /// <remarks>422 when the technology does not accept the extension, or over 200 KB per file, 1 MB per variant or 30 files.</remarks>
    [HttpPut]
    [ProducesResponseType<ComponentChangeResponse<ComponentFileResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentChangeResponse<ComponentFileResponse>>> Upsert(Guid componentId, Guid variantId, UpsertComponentFileRequest request, CancellationToken cancellationToken)
        => Ok(await componentFileAppService.UpsertAsync(componentId, variantId, User.GetUserId(), request, cancellationToken));

    /// <summary>Removes the file at <paramref name="path"/>.</summary>
    [HttpDelete]
    [ProducesResponseType<ComponentStateResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<ComponentStateResponse>> Remove(Guid componentId, Guid variantId, [FromQuery, Required] string path, CancellationToken cancellationToken)
        => Ok(await componentFileAppService.RemoveAsync(componentId, variantId, User.GetUserId(), path, cancellationToken));
}

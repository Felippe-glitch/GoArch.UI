using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using GoArchUI.Core.Api.Config;
using GoArchUI.Core.App.Tags.DataTransfer.Request;
using GoArchUI.Core.App.Tags.DataTransfer.Response;
using GoArchUI.Core.App.Tags.Service.Interface;
using GoArchUI.Core.IoC.Config.Auth;

namespace GoArchUI.Core.Api.Tags;

/// <summary>Tags are read by anyone and created, renamed and deleted by administrators only.</summary>
[ApiController]
[Route("api")]
[Produces("application/json")]
public class TagController(ITagAppService tagAppService) : ControllerBase
{
    /// <summary>Lists every tag, by name.</summary>
    [HttpGet("tags")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<TagResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<IReadOnlyList<TagResponse>>> List(CancellationToken cancellationToken)
        => Ok(await tagAppService.ListAsync(cancellationToken));

    /// <summary>Creates a tag; the slug comes from the name.</summary>
    /// <remarks>422 when another tag has the same name ignoring case, or the same slug ("Botão" and "botao").</remarks>
    [HttpPost("admin/tags")]
    [Authorize(Policy = RolePolicies.RequireAdminRole)]
    [EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
    [ProducesResponseType<TagResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<TagResponse>> Create(CreateTagRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await tagAppService.CreateAsync(request, cancellationToken));

    /// <summary>Renames a tag and generates its slug again.</summary>
    /// <remarks>Changing only the case of its own name is allowed. 422 under the same rules as creation.</remarks>
    [HttpPatch("admin/tags/{id:guid}")]
    [Authorize(Policy = RolePolicies.RequireAdminRole)]
    [EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
    [ProducesResponseType<TagResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<TagResponse>> Rename(Guid id, RenameTagRequest request, CancellationToken cancellationToken)
        => Ok(await tagAppService.RenameAsync(id, request, cancellationToken));

    /// <summary>Deletes a tag, removing it from every component.</summary>
    [HttpDelete("admin/tags/{id:guid}")]
    [Authorize(Policy = RolePolicies.RequireAdminRole)]
    [EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await tagAppService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}

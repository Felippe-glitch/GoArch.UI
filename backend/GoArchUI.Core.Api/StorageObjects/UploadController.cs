using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using GoArchUI.Core.Api.Config;
using GoArchUI.Core.Api.Extensions;
using GoArchUI.Core.App.StorageObjects.DataTransfer.Request;
using GoArchUI.Core.App.StorageObjects.DataTransfer.Response;
using GoArchUI.Core.App.StorageObjects.Service.Interface;

namespace GoArchUI.Core.Api.StorageObjects;

/// <summary>
/// Files go straight from the browser to the bucket: ask for an upload URL, PUT the file there with
/// the returned headers, then confirm. Unconfirmed uploads are deleted after 24 hours.
/// </summary>
[ApiController]
[Route("api/uploads")]
[Produces("application/json")]
[Authorize]
public class UploadController(IStorageObjectAppService storageObjectAppService) : ControllerBase
{
    /// <summary>Starts an upload and returns a pre-signed PUT URL, valid for a few minutes.</summary>
    /// <remarks>
    /// Purpose "previews"; image/png, image/jpeg, image/webp, image/gif (up to 5 MB), video/mp4 or
    /// video/webm (up to 50 MB), with a matching extension. 422 otherwise.
    /// </remarks>
    [HttpPost]
    [EnableRateLimiting(RateLimitConfig.UploadPolicyName)]
    [ProducesResponseType<UploadTicketResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<UploadTicketResponse>> Create(CreateUploadRequest request, CancellationToken cancellationToken)
        => StatusCode(StatusCodes.Status201Created, await storageObjectAppService.CreateUploadAsync(User.GetUserId(), request, cancellationToken));

    /// <summary>Confirms an upload once the file is in the bucket. Only its uploader may.</summary>
    /// <remarks>
    /// 422 when nothing was uploaded yet (the upload can still be retried), or when the file's size or
    /// type is not the declared one: it is then deleted and the upload must start over.
    /// </remarks>
    [HttpPost("{id:guid}/confirm")]
    [EnableRateLimiting(RateLimitConfig.CatalogWritePolicyName)]
    [ProducesResponseType<StorageObjectResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<StorageObjectResponse>> Confirm(Guid id, CancellationToken cancellationToken)
        => Ok(await storageObjectAppService.ConfirmAsync(id, User.GetUserId(), cancellationToken));
}

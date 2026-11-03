using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using GoArchUI.Core.App.Technologies.DataTransfer.Response;
using GoArchUI.Core.App.Technologies.Service.Interface;

namespace GoArchUI.Core.Api.Technologies;

[ApiController]
[Route("api/technologies")]
[Produces("application/json")]
public class TechnologyController(ITechnologyAppService technologyAppService) : ControllerBase
{
    /// <summary>Lists the technologies new variants can be created in, with the file extensions each accepts.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<TechnologyResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<IReadOnlyList<TechnologyResponse>>> ListActive(CancellationToken cancellationToken)
        => Ok(await technologyAppService.ListActiveAsync(cancellationToken));
}

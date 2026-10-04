using Microsoft.AspNetCore.Mvc;

using GoArchUI.Core.Api.Extensions;
using GoArchUI.Core.App.UserSettings.DataTransfer.Request;
using GoArchUI.Core.App.UserSettings.DataTransfer.Response;
using GoArchUI.Core.App.UserSettings.Service.Interface;

namespace GoArchUI.Core.Api.UserSettings;

[ApiController]
[Route("api/users/me/settings")]
[Produces("application/json")]
public class UserSettingController(IUserSettingAppService userSettingAppService) : ControllerBase
{
    /// <summary>Updates the authenticated user's preferences. Only the fields sent are changed.</summary>
    [HttpPatch]
    [ProducesResponseType<UserSettingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserSettingResponse>> EditMySettings(EditUserSettingRequest request, CancellationToken cancellationToken)
        => Ok(await userSettingAppService.EditAsync(User.GetUserId(), request, cancellationToken));
}

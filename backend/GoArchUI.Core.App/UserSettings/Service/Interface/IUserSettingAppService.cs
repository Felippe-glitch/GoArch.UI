using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.UserSettings.DataTransfer.Request;
using GoArchUI.Core.App.UserSettings.DataTransfer.Response;

namespace GoArchUI.Core.App.UserSettings.Service.Interface;

public interface IUserSettingAppService
{
    Task<UserSettingResponse> EditAsync(Guid userId, EditUserSettingRequest request, CancellationToken cancellationToken);
}

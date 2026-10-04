using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.UserSettings.DataTransfer.Request;
using GoArchUI.Core.App.UserSettings.DataTransfer.Response;
using GoArchUI.Core.App.UserSettings.Service.Interface;
using GoArchUI.Core.Domain.UserSettings.Command;
using GoArchUI.Core.Domain.UserSettings.Entity;
using GoArchUI.Core.Domain.UserSettings.Interfaces.Service;
using MapsterMapper;

namespace GoArchUI.Core.App.UserSettings.Service;

/// <summary>
/// User preference use cases: maps requests to domain commands, delegates the rules to
/// <see cref="IUserSettingService"/> and owns the transaction — the domain service never commits.
/// </summary>
public class UserSettingAppService(
    IUserSettingService userSettingService,
    IUnitOfWork unitOfWork,
    IMapper mapper) : IUserSettingAppService
{
    public async Task<UserSettingResponse> EditAsync(Guid userId, EditUserSettingRequest request, CancellationToken cancellationToken)
    {
        UserSetting settings = await userSettingService.Edit(userId, mapper.Map<EditUserSettingCommand>(request), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<UserSettingResponse>(settings);
    }
}

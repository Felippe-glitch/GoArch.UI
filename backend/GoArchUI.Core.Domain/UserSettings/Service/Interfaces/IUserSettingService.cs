using GoArchUI.Core.Domain.UserSettings.Command;
using GoArchUI.Core.Domain.UserSettings.Entity;

namespace GoArchUI.Core.Domain.UserSettings.Interfaces.Service;

public interface IUserSettingService
{
    Task<UserSetting> Edit(Guid userId, EditUserSettingCommand command, CancellationToken cancellationToken);
}

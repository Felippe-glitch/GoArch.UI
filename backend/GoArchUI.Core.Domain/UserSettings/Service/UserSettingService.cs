using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Interfaces.Service;
using GoArchUI.Core.Domain.UserSettings.Command;
using GoArchUI.Core.Domain.UserSettings.Entity;
using GoArchUI.Core.Domain.UserSettings.Interfaces.Service;

namespace GoArchUI.Core.Domain.UserSettings.Service;

public class UserSettingService(IUserService userService) : IUserSettingService
{
    public async Task<UserSetting> Edit(Guid userId, EditUserSettingCommand command, CancellationToken cancellationToken)
    {
        User user = await userService.Validate(userId, cancellationToken);
        UserSetting settings = user.Settings ?? throw new EntityNotFoundException(nameof(UserSetting));

        if (command.Theme.HasValue)
            settings.SetTheme(command.Theme.Value);
        if (command.Language is not null)
            settings.SetLanguage(command.Language);
        if (command.EmailNotifications.HasValue)
            settings.SetEmailNotifications(command.EmailNotifications.Value);
        if (command.PublicProfile.HasValue)
            settings.SetPublicProfile(command.PublicProfile.Value);

        return settings;
    }
}

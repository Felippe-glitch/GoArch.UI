using GoArchUI.Core.App.UserSettings.DataTransfer.Request;
using GoArchUI.Core.App.UserSettings.DataTransfer.Response;
using GoArchUI.Core.Domain.UserSettings.Command;
using GoArchUI.Core.Domain.UserSettings.Entity;
using Mapster;

namespace GoArchUI.Core.App.UserSettings.Profile;

public class UserSettingProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<EditUserSettingRequest, EditUserSettingCommand>();

        config.NewConfig<UserSetting, UserSettingResponse>();
    }
}

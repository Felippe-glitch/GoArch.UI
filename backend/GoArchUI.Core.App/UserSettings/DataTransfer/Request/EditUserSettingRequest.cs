using GoArchUI.Core.Domain.UserSettings.Enums;

namespace GoArchUI.Core.App.UserSettings.DataTransfer.Request;

/// <summary>Partial update: only the fields sent are changed, omitted ones keep their current value.</summary>
public class EditUserSettingRequest
{
    public ThemeEnum? Theme { get; set; }
    public string Language { get; set; }
    public bool? EmailNotifications { get; set; }
    public bool? PublicProfile { get; set; }
}

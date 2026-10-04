using GoArchUI.Core.Domain.UserSettings.Enums;

namespace GoArchUI.Core.Domain.UserSettings.Command;

/// <summary>Partial update: <c>null</c> fields keep their current value.</summary>
public class EditUserSettingCommand
{
    public ThemeEnum? Theme { get; set; }
    public string Language { get; set; }
    public bool? EmailNotifications { get; set; }
    public bool? PublicProfile { get; set; }
}

using GoArchUI.Core.Domain.UserSettings.Enums;

namespace GoArchUI.Core.App.UserSettings.DataTransfer.Response;

public record UserSettingResponse
{
    public ThemeEnum Theme { get; init; }
    public string Language { get; init; } = string.Empty;
    public bool EmailNotifications { get; init; }
    public bool PublicProfile { get; init; }
}

using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.App.Users.DataTransfer.Response;

public record UserSettingsResponse
{
    public ThemeEnum Theme { get; init; }
    public string Language { get; init; } = string.Empty;
    public bool EmailNotifications { get; init; }
    public bool PublicProfile { get; init; }
}

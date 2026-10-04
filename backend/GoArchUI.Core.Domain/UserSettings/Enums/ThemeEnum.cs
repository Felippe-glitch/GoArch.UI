using System.ComponentModel;

namespace GoArchUI.Core.Domain.UserSettings.Enums;

public enum ThemeEnum
{
    [Description("Light")]
    Light = 0,

    [Description("Dark")]
    Dark = 1,

    [Description("System")]
    System = 2,
}

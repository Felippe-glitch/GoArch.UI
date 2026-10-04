using System.ComponentModel;

namespace GoArchUI.Core.Domain.Users.Enums;

public enum AuthProvider
{
    [Description("Local")]
    Local = 0,

    [Description("Google")]
    Google = 1,

    [Description("GitHub")]
    GitHub = 2,

    [Description("Microsoft")]
    Microsoft = 3,

    [Description("Discord")]
    Discord = 4,
}

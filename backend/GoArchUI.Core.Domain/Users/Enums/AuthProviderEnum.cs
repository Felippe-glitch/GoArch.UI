using System.ComponentModel;

namespace GoArchUI.Core.Domain.Users.Enums;

public enum AuthProviderEnum
{
    [Description("Local")]
    Local = 0,

    [Description("Google")]
    Google = 1,

    [Description("GitHub")]
    GitHub = 2,
}

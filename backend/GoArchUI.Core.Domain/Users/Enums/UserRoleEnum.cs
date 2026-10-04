using System.ComponentModel;

namespace GoArchUI.Core.Domain.Users.Enums;

public enum UserRoleEnum
{
    [Description("User")]
    User = 0,

    [Description("Administrator")]
    Admin = 1,
}

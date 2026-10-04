using System.ComponentModel;

namespace GoArchUI.Core.Domain.Users.Enums;

public enum UserStatusEnum
{
    [Description("Active")]
    Active = 0,

    [Description("Suspended")]
    Suspended = 1,

    [Description("Inactive")]
    Inactive = 2,

    [Description("Deleted")]
    Deleted = 3,
}

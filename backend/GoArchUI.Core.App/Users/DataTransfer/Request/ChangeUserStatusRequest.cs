using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.App.Users.DataTransfer.Request;

public class ChangeUserStatusRequest
{
    [Required]
    [EnumDataType(typeof(UserStatusEnum))]
    public UserStatusEnum? Status { get; set; }
}

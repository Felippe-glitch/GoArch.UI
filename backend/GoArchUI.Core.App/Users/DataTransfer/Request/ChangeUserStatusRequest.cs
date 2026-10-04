using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.App.Users.DataTransfer.Request;

public class ChangeUserStatusRequest
{
    public UserStatusEnum? Status { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace GoArchUI.Core.App.Users.DataTransfer.Request;

public class ChangePasswordRequest
{
    public string CurrentPassword { get; set; }
    public string NewPassword { get; set; }
}

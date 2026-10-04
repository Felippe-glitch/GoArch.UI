using System;

namespace GoArchUI.Core.Domain.Users.Command;

public class ChangePasswordCommand
{
    public string CurrentPassword { get; set; }
    public string NewPassword { get; set; }
}

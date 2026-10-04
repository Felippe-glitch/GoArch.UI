using System.ComponentModel.DataAnnotations;

namespace GoArchUI.Core.App.Users.DataTransfer.Request;

public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;
    [Required]
    [StringLength(72, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;
}

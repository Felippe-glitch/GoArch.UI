using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.App.Common.Validation;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.App.Users.DataTransfer.Request;

public class ChangePasswordRequest
{
    /// <summary>Not held to the password policy: it may predate it. Capped like the login password.</summary>
    [Required, MaxLength(128)]
    public string CurrentPassword { get; set; }

    /// <summary>At least 8 characters and at most 72 bytes in UTF-8 (the BCrypt limit).</summary>
    [Required, MinLength(User.PasswordMinLength), MaxUtf8Bytes(User.PasswordMaxBytes)]
    public string NewPassword { get; set; }
}

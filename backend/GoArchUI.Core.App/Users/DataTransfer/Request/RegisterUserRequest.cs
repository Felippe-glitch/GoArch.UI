using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.App.Common.Validation;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.App.Users.DataTransfer.Request;

/// <summary>
/// Format checks only, so the client gets a 400 naming the field. The domain enforces the same
/// rules again, along with the ones that need the database (unique username and e-mail).
/// </summary>
public class RegisterUserRequest
{
    /// <summary>Letters and digits, optionally separated by single '-' or '_'. Stored in lowercase.</summary>
    [Required, MaxLength(User.UsernameMaxLength)]
    [RegularExpression(User.UsernamePattern,
        ErrorMessage = "The field Username can only contain letters and digits separated by single hyphens or underscores.")]
    public string Username { get; set; }

    [Required, MaxLength(User.DisplayNameMaxLength)]
    public string DisplayName { get; set; }

    [Required, EmailAddress, MaxLength(User.EmailMaxLength)]
    public string Email { get; set; }

    /// <summary>At least 8 characters and at most 72 bytes in UTF-8 (the BCrypt limit).</summary>
    [Required, MinLength(User.PasswordMinLength), MaxUtf8Bytes(User.PasswordMaxBytes)]
    public string Password { get; set; }
}

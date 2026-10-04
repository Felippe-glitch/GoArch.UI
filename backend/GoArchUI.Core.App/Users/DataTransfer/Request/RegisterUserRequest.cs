using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.App.Users.DataTransfer.Request;

public class RegisterUserRequest
{
    [Required]
    [StringLength(User.UsernameMaxLength)]
    public string Username { get; set; } = string.Empty;
    [Required]
    [StringLength(User.DisplayNameMaxLength)]
    public string DisplayName { get; set; } = string.Empty;
    [Required]
    [EmailAddress]
    [StringLength(User.EmailMaxLength)]
    public string Email { get; set; } = string.Empty;
    [Required]
    [StringLength(72, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}

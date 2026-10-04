using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.App.Users.DataTransfer.Request;

/// <summary>Public profile fields. Blank optional fields clear the stored value.</summary>
public class EditUserRequest
{
    [Required]
    [StringLength(User.DisplayNameMaxLength)]
    public string DisplayName { get; set; } = string.Empty;

    public string? AvatarUrl { get; set; }
    public string? Bio { get; set; }
    public string? WebsiteUrl { get; set; }
    public string? GithubUrl { get; set; }
    public string? LinkedinUrl { get; set; }
}

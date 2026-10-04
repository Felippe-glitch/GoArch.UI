using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Users.Command;

/// <summary>
/// Command to register a user. The password arrives in <b>plain text</b> —
/// <c>UserService.Register</c> hashes it, so callers must never hash it beforehand.
/// </summary>
public record RegisterUserCommand
{
    public string Username { get; set; }
    public string DisplayName { get; set; }
    public string Email { get; set; }
    public string Password { get; set; }
    public UserRoleEnum Role { get; set; } = UserRoleEnum.User;
}

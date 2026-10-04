using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Users.Command;

/// <summary>
/// Command to register a user. The password already arrives <b>hashed</b>
/// (the application layer hashes it before invoking the domain); <c>null</c> for
/// accounts that only sign in through external providers.
/// </summary>
public record RegisterUserCommand
{
    public string Username { get; set; }
    public string DisplayName { get; set; }
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public UserRole Role { get; set; } = UserRole.User;
}

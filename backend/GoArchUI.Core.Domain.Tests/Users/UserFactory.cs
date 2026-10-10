using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Tests.Users;

/// <summary>Builds valid users, so each test only spells out the data it cares about.</summary>
internal static class UserFactory
{
    /// <summary>Same format as the fake hasher in UserServiceTests: "hashed:" + plain password.</summary>
    public const string Password = "Senha-Forte-123";
    public const string PasswordHash = "hashed:" + Password;

    public static User Create(
        string username = "alice",
        string displayName = "Alice Silva",
        string email = "alice@example.com",
        string? passwordHash = PasswordHash,
        UserRoleEnum role = UserRoleEnum.User)
        => new(username, displayName, email, passwordHash, role);

    /// <summary>
    /// Failed-login state as loaded from the database. Only <c>IUserRepository.RegisterFailedLoginAsync</c>
    /// writes it (atomically, in SQL), so the entity has no method to set it.
    /// </summary>
    public static User WithLoginFailures(this User user, int failedLoginCount, DateTime? lockoutEnd)
    {
        typeof(User).GetProperty(nameof(User.FailedLoginCount))!.SetValue(user, failedLoginCount);
        typeof(User).GetProperty(nameof(User.LockoutEnd))!.SetValue(user, lockoutEnd);
        return user;
    }
}

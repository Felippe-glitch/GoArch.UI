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
}

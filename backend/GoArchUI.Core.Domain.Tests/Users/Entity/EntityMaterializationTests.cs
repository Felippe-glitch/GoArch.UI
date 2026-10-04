using GoArchUI.Core.Domain.Users.Entity;

namespace GoArchUI.Core.Domain.Tests.Users.Entity;

/// <summary>
/// EF Core builds the entities it reads from the database through their protected parameterless
/// constructor (protected so that application code goes through the real constructors). Nothing
/// else calls it, so removing it by accident would only surface at runtime, on the first query.
/// </summary>
public class EntityMaterializationTests
{
    [Theory]
    [InlineData(typeof(User))]
    [InlineData(typeof(UserSettings))]
    [InlineData(typeof(UserIdentity))]
    [InlineData(typeof(UserSession))]
    [InlineData(typeof(EmailVerificationToken))]
    [InlineData(typeof(PasswordResetToken))]
    public void Entity_KeepsParameterlessConstructorForEfCore(Type entityType)
    {
        object? entity = Activator.CreateInstance(entityType, nonPublic: true);

        Assert.IsType(entityType, entity);
    }
}

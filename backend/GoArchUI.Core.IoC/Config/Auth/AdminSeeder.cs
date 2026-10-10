using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using GoArchUI.Core.App.Common;
using GoArchUI.Core.Domain.Users.Command;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Enums;
using GoArchUI.Core.Domain.Users.Interfaces.Service;

namespace GoArchUI.Core.IoC.Config.Auth;

/// <summary>
/// Creates the initial admin from the <c>AdminSeed</c> configuration section. Runs only while the
/// <c>users</c> table is empty, so restarting the API never duplicates or overwrites anything.
/// </summary>
public static class AdminSeeder
{
    public static async Task SeedAdminAsync(this IServiceProvider provider, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = provider.CreateScope();
        IServiceProvider services = scope.ServiceProvider;
        ILogger logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("AdminSeeder");

        try
        {
            IUserService userService = services.GetRequiredService<IUserService>();

            if (await userService.HasAny(cancellationToken))
                return;

            string? username = configuration["AdminSeed:Username"];
            string? displayName = configuration["AdminSeed:DisplayName"];
            string? email = configuration["AdminSeed:Email"];
            string? password = configuration["AdminSeed:Password"];

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("No users registered and 'AdminSeed' (Username/Email/Password) not configured — initial admin not created.");
                return;
            }

            // The table is empty, so the e-mail cannot be taken: this always creates the account.
            User admin = (await userService.Register(new RegisterUserCommand
            {
                Username = username,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? username : displayName,
                Email = email,
                // Plain text on purpose: UserService.Register hashes it.
                Password = password,
                Role = UserRoleEnum.Admin,
            }, cancellationToken)).User;

            // The seed's email is trusted configuration, not user input awaiting confirmation.
            admin.VerifyEmail();

            await services.GetRequiredService<IUnitOfWork>().CommitAsync(cancellationToken);

            logger.LogInformation("Initial admin '{Username}' created from AdminSeed.", admin.Username);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not seed the initial admin. Is the database reachable and up to date with GoArchUI.Core.Infra/Migrations?");
        }
    }
}

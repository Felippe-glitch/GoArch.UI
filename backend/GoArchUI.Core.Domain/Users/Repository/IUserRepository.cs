using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.UserIdentities.Enums;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Repository.Filters;

namespace GoArchUI.Core.Domain.Users.Repository;

public interface IUserRepository : IGenericRepository<User>
{
    Task<User> GetByUsernameAsync(string username, CancellationToken cancellationToken);
    Task<User> GetByEmailAsync(string email, CancellationToken cancellationToken);
    Task<User> GetByIdentityAsync(AuthProviderEnum provider, string providerUserId, CancellationToken cancellationToken);
    Task<bool> HasAnyAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The account a login names (by normalized e-mail when <paramref name="isEmail"/>, else by
    /// normalized username), with the trusted device of that token hash loaded if it is one of theirs.
    /// One query either way, so a device cookie doesn't make existing accounts slower to answer.
    /// </summary>
    Task<User> GetForLoginAsync(string login, bool isEmail, string trustedDeviceTokenHash, CancellationToken cancellationToken);

    /// <summary>
    /// Owner of the session with this hash, with that session loaded even when revoked or expired
    /// (reuse detection needs it) plus every session still active at <paramref name="utcNow"/>.
    /// </summary>
    Task<User> GetBySessionTokenHashAsync(string refreshTokenHash, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>The user with every session still active at <paramref name="utcNow"/> loaded, so all of them can be revoked.</summary>
    Task<User> GetWithActiveSessionsAsync(Guid id, DateTime utcNow, CancellationToken cancellationToken);
    /// <summary>Owner of the verification token with this hash, with that token loaded (even if used or expired).</summary>
    Task<User> GetByEmailVerificationTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>
    /// Counts a failed login from an untrusted client and, on reaching <paramref name="maxAttempts"/>
    /// within <paramref name="lockoutDuration"/>, locks the account for untrusted clients for that long
    /// and resets the count for the next round. Failures older than <paramref name="lockoutDuration"/>
    /// are forgotten. Written to the database immediately and atomically, outside the unit of work:
    /// parallel wrong guesses must each count, which loading the user, changing it and saving it
    /// would not guarantee.
    /// </summary>
    Task RegisterFailedLoginAsync(Guid userId, int maxAttempts, TimeSpan lockoutDuration, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Same as <see cref="RegisterFailedLoginAsync"/>, for a trusted device's own count and lockout.</summary>
    Task RegisterFailedDeviceLoginAsync(Guid deviceId, int maxAttempts, TimeSpan lockoutDuration, DateTime utcNow, CancellationToken cancellationToken);

    Task<PaginatedResult<User>> FilterAsync(ListUsersFilter filters, CancellationToken cancellationToken)
        => FilterAsync(filters, page: 1, pageSize: 10, sortBy: "CreatedAt", sortDirection: SortDirectionEnum.Ascending, cancellationToken);

    Task<PaginatedResult<User>> FilterAsync(
        ListUsersFilter filters,
        int page,
        int pageSize,
        string sortBy,
        SortDirectionEnum sortDirection,
        CancellationToken cancellationToken);
}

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
    Task<User> GetBySessionTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken);
    Task<User> GetWithActiveSessionsAsync(Guid id, CancellationToken cancellationToken);
    /// <summary>Owner of the verification token with this hash, with that token loaded (even if used or expired).</summary>
    Task<User> GetByEmailVerificationTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>
    /// Counts a failed login and, on reaching <paramref name="maxAttempts"/>, locks the account for
    /// <paramref name="lockoutDuration"/> and resets the count for the next round. Written to the
    /// database immediately and atomically, outside the unit of work: parallel wrong guesses must
    /// each count, which loading the user, changing it and saving it would not guarantee.
    /// </summary>
    Task RegisterFailedLoginAsync(Guid userId, int maxAttempts, TimeSpan lockoutDuration, DateTime utcNow, CancellationToken cancellationToken);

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

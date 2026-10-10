using Microsoft.EntityFrameworkCore;

using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.UserIdentities.Enums;
using GoArchUI.Core.Domain.Users.Entity;
using GoArchUI.Core.Domain.Users.Repository;
using GoArchUI.Core.Domain.Users.Repository.Filters;

namespace GoArchUI.Core.Infra.Users.Repository;

public class UserRepository(GoArchUIDbContext context) : GenericRepository<User>(context), IUserRepository
{
    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        string normalized = User.NormalizeUsername(username);
        return await _context.Users
            .SingleOrDefaultAsync(u => u.Username == normalized, cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        string normalized = User.NormalizeEmail(email);
        return await _context.Users
            .SingleOrDefaultAsync(u => u.Email == normalized, cancellationToken);
    }

    /// <summary>Owner of that provider account, with that identity loaded so it can be updated.</summary>
    public async Task<User?> GetByIdentityAsync(AuthProviderEnum provider, string providerUserId, CancellationToken cancellationToken)
        => await _context.Users
            .Include(u => u.Identities.Where(i => i.Provider == provider && i.ProviderUserId == providerUserId))
            .Where(u => u.Identities.Any(i => i.Provider == provider && i.ProviderUserId == providerUserId))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> HasAnyAsync(CancellationToken cancellationToken)
        => await _context.Users.AnyAsync(cancellationToken);

    public async Task<PaginatedResult<User>> FilterAsync(
        ListUsersFilter filters,
        int page,
        int pageSize,
        string sortBy,
        SortDirectionEnum sortDirection,
        CancellationToken cancellationToken)
    {
        IQueryable<User> query = _context.Users;

        if (filters.Status.HasValue)
            query = query.Where(u => u.Status == filters.Status.Value);

        if (filters.Role.HasValue)
            query = query.Where(u => u.Role == filters.Role.Value);

        return await ListAsync(query, page, pageSize, sortBy, sortDirection);
    }

    /// <summary>
    /// Loads the session with this hash even when revoked (refresh reuse detection needs it)
    /// plus every active session (so all of them can be revoked).
    /// </summary>
    public async Task<User?> GetBySessionTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken)
        => await _context.Users
            .Include(u => u.Sessions.Where(s => s.RefreshTokenHash == refreshTokenHash || s.RevokedAt == null))
            .Where(u => u.Sessions.Any(s => s.RefreshTokenHash == refreshTokenHash))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<User?> GetWithActiveSessionsAsync(Guid id, CancellationToken cancellationToken)
        => await _context.Users
            .Include(u => u.Sessions.Where(s => s.RevokedAt == null))
            .SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

    public async Task<User?> GetByEmailVerificationTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
        => await _context.Users
            .Include(u => u.EmailVerificationTokens.Where(t => t.TokenHash == tokenHash))
            .Where(u => u.EmailVerificationTokens.Any(t => t.TokenHash == tokenHash))
            .SingleOrDefaultAsync(cancellationToken);
}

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

    public async Task<User?> GetByIdentityAsync(AuthProviderEnum provider, string providerUserId, CancellationToken cancellationToken)
        => await _context.Users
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
}

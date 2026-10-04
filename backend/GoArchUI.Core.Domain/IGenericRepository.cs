using GoArchUI.Core.CrossCutting.Pagination;

namespace GoArchUI.Core.Domain;

public interface IGenericRepository<T> where T : class
{
    Task<T> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<T> InsertAsync(T entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks the entity as modified, so SaveChanges rewrites <b>every</b> column. Only meant for
    /// <b>detached</b> entities, and then everything reachable from it is marked modified as well:
    /// new children become UPDATEs of rows that don't exist (<c>DbUpdateConcurrencyException</c>).
    /// Entities loaded through this repository are already tracked: change them and commit.
    /// </summary>
    Task<T> UpdateAsync(T entity, CancellationToken cancellationToken = default);
    Task<PaginatedResult<T>> ListAsync(IQueryable<T> query, int page, int pageSize, string sortBy = "id", SortDirectionEnum sortDirection = SortDirectionEnum.Ascending);
    Task DeleteAsync(T entity, CancellationToken cancellationToken = default);
}

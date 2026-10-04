using GoArchUI.Core.CrossCutting.Pagination;

namespace GoArchUI.Core.Domain;

public interface IGenericRepository<T> where T : class
{
    Task<T> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<T> InsertAsync(T entity, CancellationToken cancellationToken = default);
    Task<T> UpdateAsync(T entity, CancellationToken cancellationToken = default);
    Task<PaginatedResult<T>> ListAsync(IQueryable<T> query, int page, int pageSize, string sortBy = "id", SortDirection sortDirection = SortDirection.Ascending);
    Task DeleteAsync(T entity, CancellationToken cancellationToken = default);
}

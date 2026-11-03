using GoArchUI.Core.Domain.Technologies.Entity;

namespace GoArchUI.Core.Domain.Technologies.Repository;

public interface ITechnologyRepository : IGenericRepository<Technology>
{
    Task<Technology> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Active technologies by name.</summary>
    Task<IReadOnlyList<Technology>> ListActiveAsync(CancellationToken cancellationToken = default);
}

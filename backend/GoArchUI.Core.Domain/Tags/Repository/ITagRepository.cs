using GoArchUI.Core.Domain.Tags.Entity;

namespace GoArchUI.Core.Domain.Tags.Repository;

public interface ITagRepository : IGenericRepository<Tag>
{
    /// <summary>By name.</summary>
    Task<IReadOnlyList<Tag>> ListAllAsync(CancellationToken cancellationToken = default);

    /// <summary>The tags among <paramref name="slugs"/> that exist; unknown slugs are simply left out.</summary>
    Task<IReadOnlyList<Tag>> GetBySlugsAsync(IEnumerable<string> slugs, CancellationToken cancellationToken = default);

    /// <summary>The tags among <paramref name="ids"/> that exist; unknown ids are simply left out.</summary>
    Task<IReadOnlyList<Tag>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Whether another tag (not <paramref name="exceptId"/>) has this name, ignoring case.</summary>
    Task<bool> NameExistsAsync(string name, Guid? exceptId = null, CancellationToken cancellationToken = default);
}

using GoArchUI.Core.Domain.Tags.Entity;

namespace GoArchUI.Core.Domain.Tags.Repository;

public interface ITagRepository : IGenericRepository<Tag>
{
    /// <summary>The tags among <paramref name="slugs"/> that exist; unknown slugs are simply left out.</summary>
    Task<IReadOnlyList<Tag>> GetBySlugsAsync(IEnumerable<string> slugs, CancellationToken cancellationToken = default);
}

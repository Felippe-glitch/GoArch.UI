using GoArchUI.Core.Domain.StorageObjects.Entity;

namespace GoArchUI.Core.Domain.StorageObjects.Repository;

public interface IStorageObjectRepository : IGenericRepository<StorageObject>
{
    /// <summary>The objects among <paramref name="ids"/> that exist.</summary>
    Task<IReadOnlyList<StorageObject>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Uploads never confirmed, created before <paramref name="olderThan"/>, oldest first.</summary>
    Task<IReadOnlyList<StorageObject>> ListExpiredPendingAsync(DateTime olderThan, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ready objects confirmed before <paramref name="olderThan"/> that no preview references now,
    /// oldest first.
    /// </summary>
    Task<IReadOnlyList<StorageObject>> ListUnreferencedAsync(DateTime olderThan, int take, CancellationToken cancellationToken = default);
}

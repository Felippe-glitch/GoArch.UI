using Microsoft.EntityFrameworkCore;

using GoArchUI.Core.Domain.StorageObjects.Entity;
using GoArchUI.Core.Domain.StorageObjects.Enums;
using GoArchUI.Core.Domain.StorageObjects.Repository;

namespace GoArchUI.Core.Infra.StorageObjects.Repository;

public class StorageObjectRepository(GoArchUIDbContext context) : GenericRepository<StorageObject>(context), IStorageObjectRepository
{
    public async Task<IReadOnlyList<StorageObject>> ListExpiredPendingAsync(DateTime olderThan, int take, CancellationToken cancellationToken = default)
        => await _context.StorageObjects
            .Where(s => s.Status == StorageObjectStatusEnum.Pending && s.CreatedAt < olderThan)
            .OrderBy(s => s.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StorageObject>> ListUnreferencedAsync(DateTime olderThan, int take, CancellationToken cancellationToken = default)
        => await _context.StorageObjects
            .Where(s => s.Status == StorageObjectStatusEnum.Ready
                        && s.ConfirmedAt < olderThan
                        && !_context.ComponentPreviews.Any(p => p.StorageObjectId == s.Id))
            .OrderBy(s => s.ConfirmedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
}

using GoArchUI.Core.Domain.StorageObjects.Command;
using GoArchUI.Core.Domain.StorageObjects.Entity;

namespace GoArchUI.Core.Domain.StorageObjects.Interfaces.Service;

public interface IStorageObjectService
{
    Task<StorageObject> Validate(Guid id, CancellationToken cancellationToken);

    /// <summary>Records an upload about to start (pending until confirmed).</summary>
    Task<StorageObject> Create(CreateStorageObjectCommand command, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>
    /// Confirms the upload with what the bucket reports. Idempotent: confirming a ready object again
    /// changes nothing.
    /// </summary>
    Task<StorageObject> Confirm(Guid id, long actualSize, string checksum, DateTime utcNow, CancellationToken cancellationToken);
}

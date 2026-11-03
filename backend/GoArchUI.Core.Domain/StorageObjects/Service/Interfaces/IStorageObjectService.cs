using GoArchUI.Core.Domain.StorageObjects.Command;
using GoArchUI.Core.Domain.StorageObjects.Entity;

namespace GoArchUI.Core.Domain.StorageObjects.Interfaces.Service;

public interface IStorageObjectService
{
    Task<StorageObject> Validate(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Records an upload about to start (pending until confirmed): only the accepted purposes, an
    /// extension matching the content type and within the size limit of its kind.
    /// </summary>
    Task<StorageObject> Create(CreateStorageObjectCommand command, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>
    /// Confirms the upload with what the bucket reports: size and content type must be the declared
    /// ones. Idempotent: confirming a ready object again changes nothing.
    /// </summary>
    Task<StorageObject> Confirm(Guid id, long actualSize, string actualContentType, string checksum, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Only the row: the caller removes the file from the bucket.</summary>
    Task Delete(Guid id, CancellationToken cancellationToken);
}

using GoArchUI.Core.Domain.ComponentFiles.Command;
using GoArchUI.Core.Domain.ComponentFiles.Entity;

namespace GoArchUI.Core.Domain.ComponentFiles.Interfaces.Service;

public interface IComponentFileService
{
    /// <summary>
    /// Creates the file or replaces the one at the same path. The extension must be one the
    /// variant's technology accepts, within the size and count limits of <c>ComponentFileService</c>.
    /// </summary>
    Task<ComponentFile> Upsert(Guid componentId, Guid variantId, UpsertComponentFileCommand command, DateTime utcNow, CancellationToken cancellationToken);

    Task Remove(Guid componentId, Guid variantId, string path, DateTime utcNow, CancellationToken cancellationToken);
}

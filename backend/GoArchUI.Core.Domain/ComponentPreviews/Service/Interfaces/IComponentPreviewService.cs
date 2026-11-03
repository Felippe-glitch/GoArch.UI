using GoArchUI.Core.Domain.ComponentPreviews.Command;
using GoArchUI.Core.Domain.ComponentPreviews.Entity;

namespace GoArchUI.Core.Domain.ComponentPreviews.Interfaces.Service;

public interface IComponentPreviewService
{
    /// <summary>
    /// An image or video already uploaded: the storage object must be ready, uploaded by the
    /// component's author, and of a matching content type.
    /// </summary>
    Task<ComponentPreview> AddMedia(Guid componentId, Guid variantId, AddMediaPreviewCommand command, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>An external embed, from one of <paramref name="allowedHosts"/> (configuration, passed by the caller).</summary>
    Task<ComponentPreview> AddEmbed(Guid componentId, Guid variantId, AddEmbedPreviewCommand command, IReadOnlyCollection<string> allowedHosts, DateTime utcNow, CancellationToken cancellationToken);

    /// <summary>Removing a preview leaves its stored file for the cleanup job.</summary>
    Task Remove(Guid componentId, Guid variantId, Guid previewId, DateTime utcNow, CancellationToken cancellationToken);

    Task Reorder(Guid componentId, Guid variantId, ReorderComponentPreviewsCommand command, DateTime utcNow, CancellationToken cancellationToken);
}

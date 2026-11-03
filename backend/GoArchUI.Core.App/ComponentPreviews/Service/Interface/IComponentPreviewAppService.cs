using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Request;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Response;
using GoArchUI.Core.App.Components.DataTransfer.Response;

namespace GoArchUI.Core.App.ComponentPreviews.Service.Interface;

/// <summary>Only the component's author (<c>actorId</c>); anyone else's component answers not found.</summary>
public interface IComponentPreviewAppService
{
    Task<ComponentChangeResponse<ComponentPreviewResponse>> AddMediaAsync(Guid componentId, Guid variantId, Guid actorId, AddMediaPreviewRequest request, CancellationToken cancellationToken);
    Task<ComponentChangeResponse<ComponentPreviewResponse>> AddEmbedAsync(Guid componentId, Guid variantId, Guid actorId, AddEmbedPreviewRequest request, CancellationToken cancellationToken);
    Task<ComponentStateResponse> RemoveAsync(Guid componentId, Guid variantId, Guid previewId, Guid actorId, CancellationToken cancellationToken);
    Task<ComponentStateResponse> ReorderAsync(Guid componentId, Guid variantId, Guid actorId, ReorderComponentPreviewsRequest request, CancellationToken cancellationToken);
}

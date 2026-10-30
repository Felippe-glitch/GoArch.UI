using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Request;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Response;

namespace GoArchUI.Core.App.ComponentPreviews.Service.Interface;

public interface IComponentPreviewAppService
{
    Task<ComponentPreviewResponse> AddMediaAsync(Guid componentId, Guid variantId, AddMediaPreviewRequest request, CancellationToken cancellationToken);
    Task<ComponentPreviewResponse> AddEmbedAsync(Guid componentId, Guid variantId, AddEmbedPreviewRequest request, CancellationToken cancellationToken);
    Task RemoveAsync(Guid componentId, Guid variantId, Guid previewId, CancellationToken cancellationToken);
    Task ReorderAsync(Guid componentId, Guid variantId, ReorderComponentPreviewsRequest request, CancellationToken cancellationToken);
}

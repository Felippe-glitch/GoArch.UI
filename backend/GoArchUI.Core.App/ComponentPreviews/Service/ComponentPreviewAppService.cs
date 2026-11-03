using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.Common.Storage;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Request;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Response;
using GoArchUI.Core.App.ComponentPreviews.Service.Interface;
using GoArchUI.Core.App.ComponentPreviews.Settings;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.App.Components.Service.Interface;
using GoArchUI.Core.Domain.ComponentPreviews.Command;
using GoArchUI.Core.Domain.ComponentPreviews.Entity;
using GoArchUI.Core.Domain.ComponentPreviews.Interfaces.Service;
using MapsterMapper;
using Microsoft.Extensions.Options;

namespace GoArchUI.Core.App.ComponentPreviews.Service;

/// <summary>
/// Preview use cases: maps requests to domain commands, delegates the rules to
/// <see cref="IComponentPreviewService"/> (passing the configured embed hosts) and owns the
/// transaction — the domain service never commits.
/// </summary>
public class ComponentPreviewAppService(
    IComponentPreviewService componentPreviewService,
    IComponentAccess componentAccess,
    IMediaLinkFactory mediaLinks,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IOptions<EmbedSettings> embedOptions,
    TimeProvider timeProvider) : IComponentPreviewAppService
{
    private readonly EmbedSettings _embed = embedOptions.Value;

    public async Task<ComponentChangeResponse<ComponentPreviewResponse>> AddMediaAsync(Guid componentId, Guid variantId, Guid actorId, AddMediaPreviewRequest request, CancellationToken cancellationToken)
    {
        if (request.Kind is null)
            throw new ArgumentException("Kind is required.");

        await componentAccess.EnsureAuthor(componentId, actorId, cancellationToken);
        ComponentPreview preview = await componentPreviewService.AddMedia(
            componentId, variantId, mapper.Map<AddMediaPreviewCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await ToResponse(componentId, preview, cancellationToken);
    }

    public async Task<ComponentChangeResponse<ComponentPreviewResponse>> AddEmbedAsync(Guid componentId, Guid variantId, Guid actorId, AddEmbedPreviewRequest request, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(componentId, actorId, cancellationToken);
        ComponentPreview preview = await componentPreviewService.AddEmbed(
            componentId, variantId, mapper.Map<AddEmbedPreviewCommand>(request), _embed.AllowedHosts, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await ToResponse(componentId, preview, cancellationToken);
    }

    public async Task<ComponentStateResponse> RemoveAsync(Guid componentId, Guid variantId, Guid previewId, Guid actorId, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(componentId, actorId, cancellationToken);
        await componentPreviewService.Remove(componentId, variantId, previewId, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await componentAccess.StateAsync(componentId, cancellationToken);
    }

    public async Task<ComponentStateResponse> ReorderAsync(Guid componentId, Guid variantId, Guid actorId, ReorderComponentPreviewsRequest request, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(componentId, actorId, cancellationToken);
        await componentPreviewService.Reorder(
            componentId, variantId, mapper.Map<ReorderComponentPreviewsCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await componentAccess.StateAsync(componentId, cancellationToken);
    }

    private async Task<ComponentChangeResponse<ComponentPreviewResponse>> ToResponse(Guid componentId, ComponentPreview preview, CancellationToken cancellationToken)
    {
        MediaLinks links = await mediaLinks.ForObjectsAsync([preview.StorageObjectId], cancellationToken);

        return new ComponentChangeResponse<ComponentPreviewResponse>
        {
            Component = await componentAccess.StateAsync(componentId, cancellationToken),
            Item = links.Map<ComponentPreview, ComponentPreviewResponse>(mapper, preview),
        };
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;
}

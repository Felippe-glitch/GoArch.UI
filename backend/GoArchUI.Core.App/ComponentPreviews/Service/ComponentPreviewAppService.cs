using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Request;
using GoArchUI.Core.App.ComponentPreviews.DataTransfer.Response;
using GoArchUI.Core.App.ComponentPreviews.Service.Interface;
using GoArchUI.Core.App.ComponentPreviews.Settings;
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
    IUnitOfWork unitOfWork,
    IMapper mapper,
    IOptions<EmbedSettings> embedOptions,
    TimeProvider timeProvider) : IComponentPreviewAppService
{
    private readonly EmbedSettings _embed = embedOptions.Value;

    public async Task<ComponentPreviewResponse> AddMediaAsync(Guid componentId, Guid variantId, AddMediaPreviewRequest request, CancellationToken cancellationToken)
    {
        if (request.Kind is null)
            throw new ArgumentException("Kind is required.");

        ComponentPreview preview = await componentPreviewService.AddMedia(
            componentId, variantId, mapper.Map<AddMediaPreviewCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<ComponentPreviewResponse>(preview);
    }

    public async Task<ComponentPreviewResponse> AddEmbedAsync(Guid componentId, Guid variantId, AddEmbedPreviewRequest request, CancellationToken cancellationToken)
    {
        ComponentPreview preview = await componentPreviewService.AddEmbed(
            componentId, variantId, mapper.Map<AddEmbedPreviewCommand>(request), _embed.AllowedHosts, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<ComponentPreviewResponse>(preview);
    }

    public async Task RemoveAsync(Guid componentId, Guid variantId, Guid previewId, CancellationToken cancellationToken)
    {
        await componentPreviewService.Remove(componentId, variantId, previewId, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task ReorderAsync(Guid componentId, Guid variantId, ReorderComponentPreviewsRequest request, CancellationToken cancellationToken)
    {
        await componentPreviewService.Reorder(
            componentId, variantId, mapper.Map<ReorderComponentPreviewsCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;
}

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.Common.Storage;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.App.Components.Service.Interface;
using GoArchUI.Core.App.ComponentVariants.DataTransfer.Request;
using GoArchUI.Core.App.ComponentVariants.DataTransfer.Response;
using GoArchUI.Core.App.ComponentVariants.Service.Interface;
using GoArchUI.Core.Domain.ComponentVariants.Command;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Interfaces.Service;
using MapsterMapper;

namespace GoArchUI.Core.App.ComponentVariants.Service;

/// <summary>
/// Component version use cases: maps requests to domain commands, delegates the rules to
/// <see cref="IComponentVariantService"/> and owns the transaction — the domain service never commits.
/// </summary>
public class ComponentVariantAppService(
    IComponentVariantService componentVariantService,
    IComponentAccess componentAccess,
    IMediaLinkFactory mediaLinks,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider timeProvider) : IComponentVariantAppService
{
    public async Task<ComponentChangeResponse<ComponentVariantResponse>> AddAsync(Guid componentId, Guid actorId, AddComponentVariantRequest request, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(componentId, actorId, cancellationToken);
        ComponentVariant variant = await componentVariantService.Add(
            componentId, mapper.Map<AddComponentVariantCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await ToResponse(variant, cancellationToken);
    }

    public async Task<ComponentChangeResponse<ComponentVariantResponse>> EditAsync(Guid componentId, Guid variantId, Guid actorId, EditComponentVariantRequest request, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(componentId, actorId, cancellationToken);
        ComponentVariant variant = await componentVariantService.Edit(
            componentId, variantId, mapper.Map<EditComponentVariantCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await ToResponse(variant, cancellationToken);
    }

    public async Task<ComponentStateResponse> RemoveAsync(Guid componentId, Guid variantId, Guid actorId, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(componentId, actorId, cancellationToken);
        await componentVariantService.Remove(componentId, variantId, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await componentAccess.StateAsync(componentId, cancellationToken);
    }

    private async Task<ComponentChangeResponse<ComponentVariantResponse>> ToResponse(ComponentVariant variant, CancellationToken cancellationToken)
    {
        MediaLinks links = await mediaLinks.ForObjectsAsync(variant.Previews.Select(p => p.StorageObjectId), cancellationToken);

        return new ComponentChangeResponse<ComponentVariantResponse>
        {
            Component = await componentAccess.StateAsync(variant.ComponentId, cancellationToken),
            Item = links.Map<ComponentVariant, ComponentVariantResponse>(mapper, variant),
        };
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;
}

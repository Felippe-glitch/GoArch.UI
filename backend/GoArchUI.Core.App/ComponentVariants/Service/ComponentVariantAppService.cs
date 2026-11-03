using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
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
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider timeProvider) : IComponentVariantAppService
{
    public async Task<ComponentVariantResponse> AddAsync(Guid componentId, AddComponentVariantRequest request, CancellationToken cancellationToken)
    {
        ComponentVariant variant = await componentVariantService.Add(
            componentId, mapper.Map<AddComponentVariantCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<ComponentVariantResponse>(variant);
    }

    public async Task<ComponentVariantResponse> EditAsync(Guid componentId, Guid variantId, EditComponentVariantRequest request, CancellationToken cancellationToken)
    {
        ComponentVariant variant = await componentVariantService.Edit(
            componentId, variantId, mapper.Map<EditComponentVariantCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<ComponentVariantResponse>(variant);
    }

    public async Task RemoveAsync(Guid componentId, Guid variantId, CancellationToken cancellationToken)
    {
        await componentVariantService.Remove(componentId, variantId, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;
}

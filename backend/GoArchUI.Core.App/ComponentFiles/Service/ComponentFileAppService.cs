using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Request;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Response;
using GoArchUI.Core.App.ComponentFiles.Service.Interface;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.App.Components.Service.Interface;
using GoArchUI.Core.Domain.ComponentFiles.Command;
using GoArchUI.Core.Domain.ComponentFiles.Entity;
using GoArchUI.Core.Domain.ComponentFiles.Interfaces.Service;
using MapsterMapper;

namespace GoArchUI.Core.App.ComponentFiles.Service;

/// <summary>
/// Source file use cases: maps requests to domain commands, delegates the rules to
/// <see cref="IComponentFileService"/> and owns the transaction — the domain service never commits.
/// </summary>
public class ComponentFileAppService(
    IComponentFileService componentFileService,
    IComponentAccess componentAccess,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider timeProvider) : IComponentFileAppService
{
    public async Task<ComponentChangeResponse<ComponentFileResponse>> UpsertAsync(Guid componentId, Guid variantId, Guid actorId, UpsertComponentFileRequest request, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(componentId, actorId, cancellationToken);
        ComponentFile file = await componentFileService.Upsert(
            componentId, variantId, mapper.Map<UpsertComponentFileCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return new ComponentChangeResponse<ComponentFileResponse>
        {
            Component = await componentAccess.StateAsync(componentId, cancellationToken),
            Item = mapper.Map<ComponentFileResponse>(file),
        };
    }

    public async Task<ComponentStateResponse> RemoveAsync(Guid componentId, Guid variantId, Guid actorId, string path, CancellationToken cancellationToken)
    {
        await componentAccess.EnsureAuthor(componentId, actorId, cancellationToken);
        await componentFileService.Remove(componentId, variantId, path, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return await componentAccess.StateAsync(componentId, cancellationToken);
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;
}

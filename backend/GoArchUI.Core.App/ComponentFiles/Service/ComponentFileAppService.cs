using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Common;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Request;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Response;
using GoArchUI.Core.App.ComponentFiles.Service.Interface;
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
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider timeProvider) : IComponentFileAppService
{
    public async Task<ComponentFileResponse> UpsertAsync(Guid componentId, Guid variantId, UpsertComponentFileRequest request, CancellationToken cancellationToken)
    {
        ComponentFile file = await componentFileService.Upsert(
            componentId, variantId, mapper.Map<UpsertComponentFileCommand>(request), UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return mapper.Map<ComponentFileResponse>(file);
    }

    public async Task RemoveAsync(Guid componentId, Guid variantId, string path, CancellationToken cancellationToken)
    {
        await componentFileService.Remove(componentId, variantId, path, UtcNow(), cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    private DateTime UtcNow() => timeProvider.GetUtcNow().UtcDateTime;
}

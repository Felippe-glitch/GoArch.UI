using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Request;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Response;
using GoArchUI.Core.App.Components.DataTransfer.Response;

namespace GoArchUI.Core.App.ComponentFiles.Service.Interface;

/// <summary>Only the component's author (<c>actorId</c>); anyone else's component answers not found.</summary>
public interface IComponentFileAppService
{
    Task<ComponentChangeResponse<ComponentFileResponse>> UpsertAsync(Guid componentId, Guid variantId, Guid actorId, UpsertComponentFileRequest request, CancellationToken cancellationToken);
    Task<ComponentStateResponse> RemoveAsync(Guid componentId, Guid variantId, Guid actorId, string path, CancellationToken cancellationToken);
}

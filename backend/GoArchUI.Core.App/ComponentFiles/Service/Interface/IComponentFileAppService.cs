using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Request;
using GoArchUI.Core.App.ComponentFiles.DataTransfer.Response;

namespace GoArchUI.Core.App.ComponentFiles.Service.Interface;

public interface IComponentFileAppService
{
    Task<ComponentFileResponse> UpsertAsync(Guid componentId, Guid variantId, UpsertComponentFileRequest request, CancellationToken cancellationToken);
    Task RemoveAsync(Guid componentId, Guid variantId, string path, CancellationToken cancellationToken);
}

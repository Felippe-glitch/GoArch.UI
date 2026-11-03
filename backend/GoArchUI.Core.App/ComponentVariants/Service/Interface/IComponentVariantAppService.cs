using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.App.ComponentVariants.DataTransfer.Request;
using GoArchUI.Core.App.ComponentVariants.DataTransfer.Response;

namespace GoArchUI.Core.App.ComponentVariants.Service.Interface;

/// <summary>Only the component's author (<c>actorId</c>); anyone else's component answers not found.</summary>
public interface IComponentVariantAppService
{
    Task<ComponentChangeResponse<ComponentVariantResponse>> AddAsync(Guid componentId, Guid actorId, AddComponentVariantRequest request, CancellationToken cancellationToken);
    Task<ComponentChangeResponse<ComponentVariantResponse>> EditAsync(Guid componentId, Guid variantId, Guid actorId, EditComponentVariantRequest request, CancellationToken cancellationToken);
    Task<ComponentStateResponse> RemoveAsync(Guid componentId, Guid variantId, Guid actorId, CancellationToken cancellationToken);
}

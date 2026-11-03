using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.ComponentVariants.DataTransfer.Request;
using GoArchUI.Core.App.ComponentVariants.DataTransfer.Response;

namespace GoArchUI.Core.App.ComponentVariants.Service.Interface;

public interface IComponentVariantAppService
{
    Task<ComponentVariantResponse> AddAsync(Guid componentId, AddComponentVariantRequest request, CancellationToken cancellationToken);
    Task<ComponentVariantResponse> EditAsync(Guid componentId, Guid variantId, EditComponentVariantRequest request, CancellationToken cancellationToken);
    Task RemoveAsync(Guid componentId, Guid variantId, CancellationToken cancellationToken);
}

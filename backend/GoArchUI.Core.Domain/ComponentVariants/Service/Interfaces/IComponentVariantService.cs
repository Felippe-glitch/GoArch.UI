using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.ComponentVariants.Command;
using GoArchUI.Core.Domain.ComponentVariants.Entity;

namespace GoArchUI.Core.Domain.ComponentVariants.Interfaces.Service;

public interface IComponentVariantService
{
    /// <summary>The variant of an already loaded component.</summary>
    ComponentVariant Validate(Component component, Guid variantId);

    /// <summary>One variant per technology, and only in an active technology.</summary>
    Task<ComponentVariant> Add(Guid componentId, AddComponentVariantCommand command, DateTime utcNow, CancellationToken cancellationToken);

    Task<ComponentVariant> Edit(Guid componentId, Guid variantId, EditComponentVariantCommand command, DateTime utcNow, CancellationToken cancellationToken);

    Task Remove(Guid componentId, Guid variantId, DateTime utcNow, CancellationToken cancellationToken);
}

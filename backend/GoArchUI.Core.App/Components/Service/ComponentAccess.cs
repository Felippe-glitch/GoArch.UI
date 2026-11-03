using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.App.Components.Service.Interface;
using GoArchUI.Core.CrossCutting.Exceptions;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Repository;

namespace GoArchUI.Core.App.Components.Service;

public class ComponentAccess(IComponentRepository componentRepository) : IComponentAccess
{
    public async Task EnsureAuthor(Guid componentId, Guid actorId, CancellationToken cancellationToken)
    {
        Guid? authorId = await componentRepository.GetAuthorIdAsync(componentId, cancellationToken);
        if (authorId is null || authorId != actorId)
            throw new EntityNotFoundException(nameof(Component), componentId.ToString());
    }

    public async Task<ComponentStateResponse> StateAsync(Guid componentId, CancellationToken cancellationToken)
    {
        // Found by key among the entities the change loaded, so this reads no row.
        Component component = await componentRepository.GetAsync(componentId, cancellationToken)
                              ?? throw new EntityNotFoundException(nameof(Component), componentId.ToString());

        return new ComponentStateResponse { Id = component.Id, Status = component.Status, UpdatedAt = component.UpdatedAt };
    }
}

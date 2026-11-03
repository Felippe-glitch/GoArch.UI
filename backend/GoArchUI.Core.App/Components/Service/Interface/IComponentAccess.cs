using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Components.DataTransfer.Response;

namespace GoArchUI.Core.App.Components.Service.Interface;

/// <summary>Who may change a component, for the use cases of the component and of its parts.</summary>
public interface IComponentAccess
{
    /// <summary>
    /// Throws not found unless <paramref name="actorId"/> wrote the component: someone else's component
    /// is reported as missing (404), never as forbidden, so ids cannot be probed.
    /// </summary>
    Task EnsureAuthor(Guid componentId, Guid actorId, CancellationToken cancellationToken);

    /// <summary>The state of a component this request already loaded.</summary>
    Task<ComponentStateResponse> StateAsync(Guid componentId, CancellationToken cancellationToken);
}

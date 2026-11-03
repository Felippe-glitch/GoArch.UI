using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Components.DataTransfer.Request;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.CrossCutting.Pagination;

namespace GoArchUI.Core.App.Components.Service.Interface;

/// <summary>
/// Component use cases. <c>actorId</c> is the authenticated caller: only the author reads and changes
/// a component through these, and anyone else's component answers not found. Whether the caller may
/// moderate is decided by the controller (role policy); the domain still refuses an author approving
/// or rejecting their own component.
/// </summary>
public interface IComponentAppService
{
    Task<ComponentResponse> CreateAsync(Guid authorId, CreateComponentRequest request, CancellationToken cancellationToken);
    Task<ComponentResponse> GetAsync(Guid id, Guid actorId, CancellationToken cancellationToken);
    Task<ComponentResponse> EditAsync(Guid id, Guid actorId, EditComponentRequest request, CancellationToken cancellationToken);
    Task<ComponentResponse> SetTagsAsync(Guid id, Guid actorId, SetComponentTagsRequest request, CancellationToken cancellationToken);
    Task<ComponentResponse> SubmitAsync(Guid id, Guid actorId, CancellationToken cancellationToken);

    /// <summary><paramref name="canDeleteAny"/>: an administrator deletes any component, an author only their own.</summary>
    Task DeleteAsync(Guid id, Guid actorId, bool canDeleteAny, CancellationToken cancellationToken);

    Task<ComponentResponse> ApproveAsync(Guid id, Guid actorId, CancellationToken cancellationToken);
    Task<ComponentResponse> RejectAsync(Guid id, Guid actorId, RejectComponentRequest request, CancellationToken cancellationToken);

    /// <summary>Published components of authors neither deleted nor suspended, newest publication first.</summary>
    Task<PaginatedResponse<ComponentListItemResponse>> ListPublishedAsync(ListComponentsRequest request, CancellationToken cancellationToken);

    /// <summary>Same listing, for one author. Not found when the author does not exist or is deleted or suspended.</summary>
    Task<PaginatedResponse<ComponentListItemResponse>> ListPublishedByAuthorAsync(string username, PaginatedRequest<ComponentListItemResponse> request, CancellationToken cancellationToken);

    Task<PaginatedResponse<ComponentListItemResponse>> ListByAuthorAsync(Guid authorId, PaginatedRequest<ComponentListItemResponse> request, CancellationToken cancellationToken);

    Task<PaginatedResponse<ModerationQueueItemResponse>> ListPendingReviewAsync(PaginatedRequest<ModerationQueueItemResponse> request, CancellationToken cancellationToken);

    Task<ComponentDetailsResponse> GetPublishedBySlugAsync(string username, string slug, CancellationToken cancellationToken);

    /// <summary>Any status, files included.</summary>
    Task<ModerationComponentDetailsResponse> GetForModerationAsync(Guid id, CancellationToken cancellationToken);
}

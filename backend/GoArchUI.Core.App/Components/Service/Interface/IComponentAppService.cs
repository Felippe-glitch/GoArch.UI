using System;
using System.Threading;
using System.Threading.Tasks;
using GoArchUI.Core.App.Components.DataTransfer.Request;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.CrossCutting.Pagination;

namespace GoArchUI.Core.App.Components.Service.Interface;

/// <summary>
/// Component use cases. Who may edit, approve or reject is checked by the caller (controllers),
/// except what the domain enforces itself (an author never approves their own component).
/// </summary>
public interface IComponentAppService
{
    Task<ComponentResponse> CreateAsync(Guid authorId, CreateComponentRequest request, CancellationToken cancellationToken);
    Task<ComponentResponse> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<ComponentResponse> EditAsync(Guid id, EditComponentRequest request, CancellationToken cancellationToken);
    Task<ComponentResponse> SetTagsAsync(Guid id, SetComponentTagsRequest request, CancellationToken cancellationToken);
    Task<ComponentResponse> SubmitAsync(Guid id, CancellationToken cancellationToken);
    Task<ComponentResponse> ApproveAsync(Guid id, Guid actorId, CancellationToken cancellationToken);
    Task<ComponentResponse> RejectAsync(Guid id, RejectComponentRequest request, CancellationToken cancellationToken);

    /// <summary>Published components of authors neither deleted nor suspended, newest publication first.</summary>
    Task<PaginatedResponse<ComponentListItemResponse>> ListPublishedAsync(ListComponentsRequest request, CancellationToken cancellationToken);

    /// <summary>Every component of the author, in any status, most recently changed first.</summary>
    Task<PaginatedResponse<ComponentListItemResponse>> ListByAuthorAsync(Guid authorId, PaginatedRequest<ComponentListItemResponse> request, CancellationToken cancellationToken);

    /// <summary>The moderation queue, oldest submission first, with each author's account status.</summary>
    Task<PaginatedResponse<ModerationQueueItemResponse>> ListPendingReviewAsync(PaginatedRequest<ModerationQueueItemResponse> request, CancellationToken cancellationToken);

    /// <summary>The public page <c>/u/{username}/{slug}</c> of a published component, files included; the username ignores case.</summary>
    Task<ComponentDetailsResponse> GetPublishedBySlugAsync(string username, string slug, CancellationToken cancellationToken);
}

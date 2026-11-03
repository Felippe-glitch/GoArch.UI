using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.CrossCutting.Pagination;

namespace GoArchUI.Core.App.Components.DataTransfer.Request;

/// <summary>A page of the moderation queue, oldest submission first. The sort fields are ignored.</summary>
public class ListModerationQueueRequest : PaginatedRequest<ModerationQueueItemResponse>
{
    public ListModerationQueueRequest() : base(pageSize: 20) { }
}

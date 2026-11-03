using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.CrossCutting.Pagination;

namespace GoArchUI.Core.App.Components.DataTransfer.Request;

/// <summary>A page of one author's components. The order is fixed, so the sort fields are ignored.</summary>
public class ListAuthorComponentsRequest : PaginatedRequest<ComponentListItemResponse>
{
    public ListAuthorComponentsRequest() : base(pageSize: 20) { }
}

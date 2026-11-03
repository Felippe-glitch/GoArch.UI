using System.Collections.Generic;
using GoArchUI.Core.App.Components.DataTransfer.Response;
using GoArchUI.Core.CrossCutting.Pagination;

namespace GoArchUI.Core.App.Components.DataTransfer.Request;

/// <summary>
/// Paginated public listing, newest publication first. The order is fixed (it follows the partial
/// index on published_at), so the sort fields of <see cref="PaginatedRequest{T}"/> are ignored.
/// </summary>
public class ListComponentsRequest : PaginatedRequest<ComponentListItemResponse>
{
    /// <summary>Part of the title, ignoring case.</summary>
    public string Search { get; set; }

    /// <summary>Slug of a technology: only components with a variant in it.</summary>
    public string Technology { get; set; }

    /// <summary>Tag slugs (<c>tags=a&amp;tags=b</c>): only components with every one of them.</summary>
    public List<string> Tags { get; set; }

    public ListComponentsRequest() : base(pageSize: 20) { }
}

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

    /// <summary>Only components with a variant in this technology.</summary>
    public string TechnologySlug { get; set; }

    /// <summary>Only components with every one of these tags.</summary>
    public List<string> TagSlugs { get; set; }

    public ListComponentsRequest() : base(pageSize: 20) { }
}

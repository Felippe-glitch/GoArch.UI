using System.Collections.Generic;

namespace GoArchUI.Core.CrossCutting.Pagination;

public record PaginatedResponse<T>
{
    public IReadOnlyList<T> Data { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int Total { get; init; }
    public int TotalPages { get; init; }
}

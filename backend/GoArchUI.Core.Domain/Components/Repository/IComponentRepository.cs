using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Repository.Filters;
using GoArchUI.Core.Domain.Components.Repository.Projections;

namespace GoArchUI.Core.Domain.Components.Repository;

public interface IComponentRepository : IGenericRepository<Component>
{
    /// <summary>The component with its variants, their files and previews, and its tags: everything an edit may touch.</summary>
    Task<Component> GetAggregateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken = default);

    // Read side: projections straight from the database, never the aggregate. Listings never read
    // file contents.

    /// <summary>Published components, newest publication first; authors deleted or suspended are left out.</summary>
    Task<PaginatedResult<ComponentSummary>> ListPublishedAsync(ListComponentsFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Every component of the author, in any status, most recently changed first.</summary>
    Task<PaginatedResult<ComponentSummary>> ListByAuthorAsync(Guid authorId, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>The moderation queue: waiting for review, oldest submission first, whatever the author's status.</summary>
    Task<PaginatedResult<ComponentSummary>> ListPendingReviewAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>
    /// The public page of a published component, files included. Null when the slug is unknown, not
    /// published, or its author is deleted or suspended.
    /// </summary>
    Task<ComponentDetails> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken = default);
}

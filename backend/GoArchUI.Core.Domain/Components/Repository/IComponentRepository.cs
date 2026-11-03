using GoArchUI.Core.CrossCutting.Pagination;
using GoArchUI.Core.Domain.Components.Entity;
using GoArchUI.Core.Domain.Components.Repository.Filters;
using GoArchUI.Core.Domain.Components.Repository.Projections;

namespace GoArchUI.Core.Domain.Components.Repository;

public interface IComponentRepository : IGenericRepository<Component>
{
    /// <summary>The component with its variants, their files and previews, and its tags: everything an edit may touch.</summary>
    Task<Component> GetAggregateAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Null when the component does not exist. Lets callers check ownership without loading the aggregate.</summary>
    Task<Guid?> GetAuthorIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Whether the author already has a component with this slug (slugs are unique per author).</summary>
    Task<bool> SlugExistsAsync(Guid authorId, string slug, CancellationToken cancellationToken = default);

    // Read side: projections straight from the database, never the aggregate. Listings never read
    // file contents.

    /// <summary>Published components, newest publication first; authors deleted or suspended are left out.</summary>
    Task<PaginatedResult<ComponentSummary>> ListPublishedAsync(ListComponentsFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Every component of the author, in any status, most recently changed first.</summary>
    Task<PaginatedResult<ComponentSummary>> ListByAuthorAsync(Guid authorId, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>The moderation queue: waiting for review, oldest submission first, whatever the author's status.</summary>
    Task<PaginatedResult<ComponentSummary>> ListPendingReviewAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>
    /// The public page <c>/u/{username}/{slug}</c> of a published component, files included. The
    /// username is matched ignoring case. Null when there is no such component, it is not published,
    /// or its author is deleted or suspended.
    /// </summary>
    Task<ComponentDetails> GetPublishedBySlugAsync(string username, string slug, CancellationToken cancellationToken = default);

    /// <summary>Same page in any status and whatever the author's status, for moderation. Null when the component does not exist.</summary>
    Task<ComponentDetails> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default);
}

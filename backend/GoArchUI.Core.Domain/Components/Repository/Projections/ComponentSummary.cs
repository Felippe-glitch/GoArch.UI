using GoArchUI.Core.Domain.Components.Enums;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Components.Repository.Projections;

/// <summary>A component in a listing. Read straight from the database; carries no file contents.</summary>
public record ComponentSummary
{
    public Guid Id { get; init; }
    public string Slug { get; init; }
    public string Title { get; init; }
    public ComponentStatusEnum Status { get; init; }
    public string AuthorUsername { get; init; }
    public string AuthorAvatarUrl { get; init; }
    /// <summary>For the moderation queue, which does not filter on it; left out of public responses.</summary>
    public UserStatusEnum AuthorStatus { get; init; }
    /// <summary>One per variant, in the order the variants were created.</summary>
    public IReadOnlyList<CatalogRef> Technologies { get; init; } = [];
    /// <summary>By name.</summary>
    public IReadOnlyList<CatalogRef> Tags { get; init; } = [];
    /// <summary>Storage key of the first image preview (lowest sort order) of the first variant that has one.</summary>
    public string CoverObjectKey { get; init; }
    public DateTime UpdatedAt { get; init; }
    public DateTime? SubmittedAt { get; init; }
    public DateTime? PublishedAt { get; init; }
}

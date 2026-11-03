using GoArchUI.Core.Domain.Components.Enums;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.Domain.Components.Repository.Projections;

/// <summary>The page of a component: the public one, or the moderator's (any status).</summary>
public record ComponentDetails
{
    public Guid Id { get; init; }
    public string Slug { get; init; }
    public string Title { get; init; }
    public string Description { get; init; }
    public string License { get; init; }
    public ComponentStatusEnum Status { get; init; }
    public string ReviewNote { get; init; }
    public string AuthorUsername { get; init; }
    public string AuthorDisplayName { get; init; }
    public string AuthorAvatarUrl { get; init; }
    /// <summary>For moderation; left out of the public page.</summary>
    public UserStatusEnum AuthorStatus { get; init; }
    public IReadOnlyList<CatalogRef> Tags { get; init; } = [];
    /// <summary>In the order the variants were created.</summary>
    public IReadOnlyList<ComponentVariantDetails> Variants { get; init; } = [];
    public DateTime UpdatedAt { get; init; }
    public DateTime? SubmittedAt { get; init; }
    public DateTime? PublishedAt { get; init; }
}

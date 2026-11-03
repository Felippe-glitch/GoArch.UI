namespace GoArchUI.Core.Domain.Components.Repository.Projections;

/// <summary>The public page of a published component.</summary>
public record ComponentDetails
{
    public Guid Id { get; init; }
    public string Slug { get; init; }
    public string Title { get; init; }
    public string Description { get; init; }
    public string License { get; init; }
    public string AuthorUsername { get; init; }
    public string AuthorDisplayName { get; init; }
    public string AuthorAvatarUrl { get; init; }
    public IReadOnlyList<CatalogRef> Tags { get; init; } = [];
    /// <summary>In the order the variants were created.</summary>
    public IReadOnlyList<ComponentVariantDetails> Variants { get; init; } = [];
    public DateTime UpdatedAt { get; init; }
    public DateTime? PublishedAt { get; init; }
}

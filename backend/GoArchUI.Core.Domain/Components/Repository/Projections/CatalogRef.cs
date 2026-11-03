namespace GoArchUI.Core.Domain.Components.Repository.Projections;

/// <summary>A technology or tag as shown next to a component: slug for links and filters, name for display.</summary>
public record CatalogRef
{
    public string Slug { get; init; }
    public string Name { get; init; }
}

namespace GoArchUI.Core.App.Components.DataTransfer.Response;

/// <summary>A technology or tag shown next to a component: the slug for links and filters, the name for display.</summary>
public record CatalogRefResponse
{
    public string Slug { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}

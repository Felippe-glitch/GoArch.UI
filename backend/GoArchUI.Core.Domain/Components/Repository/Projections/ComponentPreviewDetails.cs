using GoArchUI.Core.Domain.ComponentPreviews.Enums;

namespace GoArchUI.Core.Domain.Components.Repository.Projections;

public record ComponentPreviewDetails
{
    public Guid Id { get; init; }
    public PreviewKindEnum Kind { get; init; }
    /// <summary>Images and videos: storage key, turned into a URL by the API.</summary>
    public string ObjectKey { get; init; }
    /// <summary>Images and videos: the stored content type.</summary>
    public string ContentType { get; init; }
    /// <summary>Embeds: the https URL.</summary>
    public string Url { get; init; }
    public string AltText { get; init; }
    public int SortOrder { get; init; }
}

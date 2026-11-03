using System;
using GoArchUI.Core.Domain.ComponentPreviews.Enums;

namespace GoArchUI.Core.App.Components.DataTransfer.Response;

public record ComponentPreviewDetailsResponse
{
    public Guid Id { get; init; }
    public PreviewKindEnum Kind { get; init; }
    /// <summary>Images and videos: public URL of the file.</summary>
    public string MediaUrl { get; init; }
    /// <summary>Images and videos: the stored content type.</summary>
    public string ContentType { get; init; }
    /// <summary>Embeds: the https URL.</summary>
    public string Url { get; init; }
    public string AltText { get; init; }
    public int SortOrder { get; init; }
}

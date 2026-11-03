using System;
using GoArchUI.Core.Domain.ComponentPreviews.Enums;

namespace GoArchUI.Core.App.ComponentPreviews.DataTransfer.Response;

public record ComponentPreviewResponse
{
    public Guid Id { get; init; }
    public PreviewKindEnum Kind { get; init; }
    /// <summary>Images and videos only.</summary>
    public Guid? StorageObjectId { get; init; }
    /// <summary>Images and videos only: public URL of the file.</summary>
    public string MediaUrl { get; init; }
    /// <summary>Images and videos only.</summary>
    public string ContentType { get; init; }
    /// <summary>Embeds only.</summary>
    public string Url { get; init; }
    public string AltText { get; init; }
    public int SortOrder { get; init; }
    public DateTime CreatedAt { get; init; }
}

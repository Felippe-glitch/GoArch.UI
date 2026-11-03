using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.ComponentPreviews.Entity;

namespace GoArchUI.Core.App.ComponentPreviews.DataTransfer.Request;

/// <summary>An external embed: an https URL from one of the configured hosts.</summary>
public class AddEmbedPreviewRequest
{
    [Required, Url]
    public string Url { get; set; }

    [MaxLength(ComponentPreview.AltTextMaxLength)]
    public string AltText { get; set; }
}

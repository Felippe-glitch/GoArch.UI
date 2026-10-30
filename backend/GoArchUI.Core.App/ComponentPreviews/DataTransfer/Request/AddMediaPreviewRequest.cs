using System;
using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.ComponentPreviews.Entity;
using GoArchUI.Core.Domain.ComponentPreviews.Enums;

namespace GoArchUI.Core.App.ComponentPreviews.DataTransfer.Request;

/// <summary>An image or video already uploaded and confirmed by the component's author.</summary>
public class AddMediaPreviewRequest
{
    /// <summary>IMAGE or VIDEO.</summary>
    public PreviewKindEnum? Kind { get; set; }

    public Guid StorageObjectId { get; set; }

    [MaxLength(ComponentPreview.AltTextMaxLength)]
    public string AltText { get; set; }
}

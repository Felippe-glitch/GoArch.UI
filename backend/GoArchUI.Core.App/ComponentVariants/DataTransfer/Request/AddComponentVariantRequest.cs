using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.ComponentVariants.Entity;
using GoArchUI.Core.Domain.Technologies.Entity;

namespace GoArchUI.Core.App.ComponentVariants.DataTransfer.Request;

/// <summary>The component in one more technology. One version per technology, and only in an active one.</summary>
public class AddComponentVariantRequest
{
    [Required, MaxLength(Technology.SlugMaxLength)]
    public string TechnologySlug { get; set; }

    /// <summary>E.g. "20", "20.1", "19.0.0".</summary>
    [Required, MaxLength(ComponentVariant.FrameworkVersionMaxLength)]
    public string FrameworkVersion { get; set; }

    /// <summary>Path of the file the preview starts from; it must be uploaded before submitting.</summary>
    [Required, MaxLength(CatalogText.FilePathMaxLength)]
    public string EntryPath { get; set; }
}

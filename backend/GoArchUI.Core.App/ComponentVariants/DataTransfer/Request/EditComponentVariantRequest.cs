using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.ComponentVariants.Entity;

namespace GoArchUI.Core.App.ComponentVariants.DataTransfer.Request;

/// <summary>Partial update: only the fields sent change.</summary>
public class EditComponentVariantRequest
{
    [MaxLength(ComponentVariant.FrameworkVersionMaxLength)]
    public string FrameworkVersion { get; set; }

    [MaxLength(CatalogText.FilePathMaxLength)]
    public string EntryPath { get; set; }
}

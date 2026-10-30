using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.ComponentVariants.Entity;

namespace GoArchUI.Core.App.ComponentVariants.DataTransfer.Request;

public class EditComponentVariantRequest
{
    [Required, MaxLength(ComponentVariant.FrameworkVersionMaxLength)]
    public string FrameworkVersion { get; set; }

    [Required, MaxLength(CatalogText.FilePathMaxLength)]
    public string EntryPath { get; set; }
}

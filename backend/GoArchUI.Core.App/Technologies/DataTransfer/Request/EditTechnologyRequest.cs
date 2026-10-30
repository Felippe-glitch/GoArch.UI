using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Enums;

namespace GoArchUI.Core.App.Technologies.DataTransfer.Request;

/// <summary>Replaces the technology's data; the slug never changes. Deactivating stops new versions, existing ones stay.</summary>
public class EditTechnologyRequest
{
    [Required, MaxLength(Technology.NameMaxLength)]
    public string Name { get; set; }

    public PreviewTypeEnum? PreviewType { get; set; }

    /// <summary>Preview provider settings as JSON. Blank clears it.</summary>
    public string PreviewConfig { get; set; }

    [Required, MinLength(1)]
    public List<string> AllowedExtensions { get; set; } = [];

    public bool IsActive { get; set; }
}

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.Technologies.Entity;
using GoArchUI.Core.Domain.Technologies.Enums;

namespace GoArchUI.Core.App.Technologies.DataTransfer.Request;

public class CreateTechnologyRequest
{
    [Required, MinLength(Technology.SlugMinLength), MaxLength(Technology.SlugMaxLength)]
    [RegularExpression(CatalogText.SlugPattern,
        ErrorMessage = "The field Slug can only contain lowercase letters and digits separated by single hyphens.")]
    public string Slug { get; set; }

    [Required, MaxLength(Technology.NameMaxLength)]
    public string Name { get; set; }

    public PreviewTypeEnum? PreviewType { get; set; }

    /// <summary>Preview provider settings as JSON, e.g. {"provider":"stackblitz","template":"angular-cli"}.</summary>
    public string PreviewConfig { get; set; }

    /// <summary>File extensions the technology's components may have, e.g. ".ts", ".html".</summary>
    [Required, MinLength(1)]
    public List<string> AllowedExtensions { get; set; } = [];

    public bool IsActive { get; set; }
}

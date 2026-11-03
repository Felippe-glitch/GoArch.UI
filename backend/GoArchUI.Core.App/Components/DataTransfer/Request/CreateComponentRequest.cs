using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Common;
using GoArchUI.Core.Domain.Components.Entity;

namespace GoArchUI.Core.App.Components.DataTransfer.Request;

/// <summary>
/// Format checks only, so the client gets a 400 naming the field. The domain enforces the same
/// rules again, along with the ones that need the database (unique slug).
/// </summary>
public class CreateComponentRequest
{
    /// <summary>Lowercase letters and digits separated by single hyphens. Used in the component's URL.</summary>
    [Required, MinLength(Component.SlugMinLength), MaxLength(Component.SlugMaxLength)]
    [RegularExpression(CatalogText.SlugPattern,
        ErrorMessage = "The field Slug can only contain lowercase letters and digits separated by single hyphens.")]
    public string Slug { get; set; }

    [Required, MinLength(Component.TitleMinLength), MaxLength(Component.TitleMaxLength)]
    public string Title { get; set; }

    [MaxLength(Component.DescriptionMaxLength)]
    public string Description { get; set; }

    /// <summary>SPDX identifier: MIT, Apache-2.0, BSD-3-Clause, ISC, MPL-2.0 or Unlicense.</summary>
    [Required, MaxLength(Licenses.MaxLength)]
    public string License { get; set; }
}

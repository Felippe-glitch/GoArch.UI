using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Components.Entity;

namespace GoArchUI.Core.App.Components.DataTransfer.Request;

/// <summary>Replaces the component's data. A blank description clears it.</summary>
public class EditComponentRequest
{
    [Required, MinLength(Component.TitleMinLength), MaxLength(Component.TitleMaxLength)]
    public string Title { get; set; }

    [MaxLength(Component.DescriptionMaxLength)]
    public string Description { get; set; }

    /// <summary>SPDX identifier: MIT, Apache-2.0, BSD-3-Clause, ISC, MPL-2.0 or Unlicense.</summary>
    [Required, MaxLength(Licenses.MaxLength)]
    public string License { get; set; }
}

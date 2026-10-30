using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Components.Service;

namespace GoArchUI.Core.App.Components.DataTransfer.Request;

/// <summary>The complete tag set, by slug: tags left out are removed. Every tag must exist.</summary>
public class SetComponentTagsRequest
{
    [Required, MaxLength(ComponentService.MaxTags)]
    public List<string> TagSlugs { get; set; } = [];
}

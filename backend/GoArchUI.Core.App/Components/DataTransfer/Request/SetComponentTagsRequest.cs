using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using GoArchUI.Core.Domain.Components.Service;

namespace GoArchUI.Core.App.Components.DataTransfer.Request;

/// <summary>
/// The complete tag set, by id: tags left out are removed. Every tag must already exist (only
/// administrators create tags); unknown ids are refused with 422.
/// </summary>
public class SetComponentTagsRequest
{
    [Required, MaxLength(ComponentService.MaxTags)]
    public List<Guid> TagIds { get; set; } = [];
}

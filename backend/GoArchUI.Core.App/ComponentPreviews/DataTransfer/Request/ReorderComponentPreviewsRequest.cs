using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GoArchUI.Core.App.ComponentPreviews.DataTransfer.Request;

public class ReorderComponentPreviewsRequest
{
    /// <summary>Every preview id of the version, each once, in the new order.</summary>
    [Required]
    public List<Guid> OrderedIds { get; set; } = [];
}

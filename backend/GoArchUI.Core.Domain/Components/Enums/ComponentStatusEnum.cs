using System.ComponentModel;

namespace GoArchUI.Core.Domain.Components.Enums;

/// <summary>
/// Moderation flow: Draft → PendingReview → Published, or back to Rejected (editable again) and
/// resubmitted. Only Draft and Rejected components can be edited.
/// </summary>
public enum ComponentStatusEnum
{
    [Description("Draft")]
    Draft = 0,

    [Description("Pending review")]
    PendingReview = 1,

    [Description("Published")]
    Published = 2,

    [Description("Rejected")]
    Rejected = 3,
}

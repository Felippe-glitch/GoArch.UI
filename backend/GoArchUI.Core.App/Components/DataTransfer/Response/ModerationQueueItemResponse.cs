using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.App.Components.DataTransfer.Response;

/// <summary>
/// A component in the moderation queue. Adds the author's account status, which the queue does not
/// filter on, so the moderator can tell a suspended author's submission apart. Kept out of the
/// public listing on purpose.
/// </summary>
public record ModerationQueueItemResponse : ComponentListItemResponse
{
    public UserStatusEnum AuthorStatus { get; init; }
}

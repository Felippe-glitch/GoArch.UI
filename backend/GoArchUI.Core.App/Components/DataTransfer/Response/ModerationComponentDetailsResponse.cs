using System;
using GoArchUI.Core.Domain.Components.Enums;
using GoArchUI.Core.Domain.Users.Enums;

namespace GoArchUI.Core.App.Components.DataTransfer.Response;

/// <summary>The page of a component as the moderator reviews it: any status, with the author's account status.</summary>
public record ModerationComponentDetailsResponse : ComponentDetailsResponse
{
    public ComponentStatusEnum Status { get; init; }
    /// <summary>Why the last review rejected it.</summary>
    public string ReviewNote { get; init; }
    public DateTime? SubmittedAt { get; init; }
    public UserStatusEnum AuthorStatus { get; init; }
}

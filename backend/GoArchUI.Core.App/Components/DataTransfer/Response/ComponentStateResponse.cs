using System;
using GoArchUI.Core.Domain.Components.Enums;

namespace GoArchUI.Core.App.Components.DataTransfer.Response;

/// <summary>
/// The component after a change to one of its parts. A published component goes back to DRAFT on any
/// change, which this status shows so the client can tell the author it left the catalog.
/// </summary>
public record ComponentStateResponse
{
    public Guid Id { get; init; }
    public ComponentStatusEnum Status { get; init; }
    public DateTime UpdatedAt { get; init; }
}

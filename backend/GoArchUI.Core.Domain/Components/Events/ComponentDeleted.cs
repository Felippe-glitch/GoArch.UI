using GoArchUI.Core.Domain.Common.Events;

namespace GoArchUI.Core.Domain.Components.Events;

/// <summary>
/// A component and everything under it was deleted. Lets the data kept elsewhere about it (likes and
/// comments in Cassandra) be cleaned up. The public properties are the stored payload; the
/// <see cref="IDomainEvent"/> members are implemented explicitly so they stay out of it.
/// </summary>
public record ComponentDeleted(Guid ComponentId, Guid AuthorId, DateTime DeletedAt) : IDomainEvent
{
    string IDomainEvent.EventType => nameof(ComponentDeleted);

    Guid IDomainEvent.AggregateId => ComponentId;

    DateTime IDomainEvent.OccurredAt => DeletedAt;
}

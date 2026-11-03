namespace GoArchUI.Core.Domain.Common.Events;

/// <summary>
/// Something that happened in the domain that other parts of the system (or other stores, such as
/// Cassandra) may need to react to later. Recorded through <see cref="IDomainEventOutbox"/>.
/// </summary>
public interface IDomainEvent
{
    /// <summary>Stable name, stored with the event: never rename it once events of the type exist.</summary>
    string EventType { get; }
    Guid AggregateId { get; }
    DateTime OccurredAt { get; }
}

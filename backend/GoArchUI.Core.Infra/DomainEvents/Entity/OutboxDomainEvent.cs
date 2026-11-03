using System.Text.Json;

using GoArchUI.Core.Domain.Common.Events;

namespace GoArchUI.Core.Infra.DomainEvents.Entity;

/// <summary>
/// A domain event waiting for its consumers (transactional outbox). Written in the same transaction
/// as the change that raised it, so a rolled-back change never announces anything and a committed
/// one never loses its event. Persistence-only, like <c>OutboxEmail</c>. No consumer exists yet:
/// <see cref="ProcessedAt"/>, <see cref="Attempts"/> and <see cref="LastError"/> are for the one
/// that will clean up Cassandra.
/// </summary>
public class OutboxDomainEvent
{
    public const int EventTypeMaxLength = 100;
    public const int LastErrorMaxLength = 1000;

    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web);

    public Guid Id { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public Guid AggregateId { get; private set; }
    /// <summary>The event's own properties as JSON (camelCase).</summary>
    public string Payload { get; private set; } = string.Empty;
    public DateTime OccurredAt { get; private set; }
    public DateTime? ProcessedAt { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }

    private OutboxDomainEvent() { }

    public static OutboxDomainEvent Create(IDomainEvent domainEvent) => new()
    {
        Id = Guid.CreateVersion7(),
        EventType = domainEvent.EventType,
        AggregateId = domainEvent.AggregateId,
        Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), PayloadOptions),
        OccurredAt = domainEvent.OccurredAt,
    };
}

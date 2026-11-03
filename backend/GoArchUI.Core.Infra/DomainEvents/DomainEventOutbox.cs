using GoArchUI.Core.Domain.Common.Events;
using GoArchUI.Core.Infra.DomainEvents.Entity;

namespace GoArchUI.Core.Infra.DomainEvents;

/// <summary>
/// Records domain events as outbox rows on the request's DbContext. Nothing is written until the use
/// case commits, which makes the event part of the same transaction as the change that raised it.
/// </summary>
public class DomainEventOutbox(GoArchUIDbContext context) : IDomainEventOutbox
{
    public void Enqueue(IDomainEvent domainEvent)
        => context.DomainEventsOutbox.Add(OutboxDomainEvent.Create(domainEvent));
}

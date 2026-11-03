namespace GoArchUI.Core.Domain.Common.Events;

/// <summary>
/// Records domain events in the same transaction as the change that raised them: the use case's
/// commit stores both or neither. A consumer delivers them afterwards (none exists yet).
/// </summary>
public interface IDomainEventOutbox
{
    void Enqueue(IDomainEvent domainEvent);
}

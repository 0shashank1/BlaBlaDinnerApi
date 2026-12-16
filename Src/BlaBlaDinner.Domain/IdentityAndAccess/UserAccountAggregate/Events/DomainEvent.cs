namespace BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Events;

/// <summary>
/// Base for in-memory domain events raised by UserAccount. The application layer writes them
/// to the outbox atomically with the aggregate state. AggregateVersion is filled in by the root.
/// </summary>
public abstract record DomainEvent
{
    public Guid EventId { get; } = Guid.CreateVersion7();
    public Guid AggregateId { get; init; }
    public int AggregateVersion { get; internal set; }
    public DateTime OccurredAtUtc { get; init; }
}

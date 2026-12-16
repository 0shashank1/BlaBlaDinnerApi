namespace BlaBlaDinner.Domain.Reviews.Events;

/// <summary>
/// Base for in-memory events from all three Reviews aggregates; AggregateVersion is filled in by
/// the owning root before events are appended to the outbox.
/// </summary>
public abstract record DomainEvent
{
    public Guid EventId { get; } = Guid.CreateVersion7();
    public Guid AggregateId { get; init; }
    public int AggregateVersion { get; internal set; }
    public DateTime OccurredAtUtc { get; init; }
}

namespace BlaBlaDinner.Domain.Profiles.Events;

/// <summary>
/// Base for in-memory domain events raised by profile aggregates. AggregateVersion is filled in
/// by the aggregate root before the events are appended to the outbox.
/// </summary>
public abstract record DomainEvent
{
    public Guid EventId { get; } = Guid.CreateVersion7();
    public Guid AggregateId { get; init; }
    public int AggregateVersion { get; internal set; }
    public DateTime OccurredAtUtc { get; init; }
}

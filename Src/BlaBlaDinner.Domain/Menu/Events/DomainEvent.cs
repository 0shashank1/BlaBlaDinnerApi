namespace BlaBlaDinner.Domain.Menu.Events;

/// <summary>Base for in-memory Menu events; AggregateVersion is filled in by the Menu root.</summary>
public abstract record DomainEvent
{
    public Guid EventId { get; } = Guid.CreateVersion7();
    public Guid AggregateId { get; init; }
    public int AggregateVersion { get; internal set; }
    public DateTime OccurredAtUtc { get; init; }
}

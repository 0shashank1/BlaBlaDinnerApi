namespace BlaBlaDinner.Domain.Booking.Events;

/// <summary>Base for in-memory Booking events; AggregateVersion is filled in by the root.</summary>
public abstract record DomainEvent
{
    public Guid EventId { get; } = Guid.CreateVersion7();
    public Guid AggregateId { get; init; }
    public int AggregateVersion { get; internal set; }
    public DateTime OccurredAtUtc { get; init; }
}

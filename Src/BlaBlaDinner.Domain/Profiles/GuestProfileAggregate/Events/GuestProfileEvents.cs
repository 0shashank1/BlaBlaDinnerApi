using BlaBlaDinner.Domain.Profiles.Events;

namespace BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.Events;

public sealed record GuestProfileCreated : DomainEvent
{
    public GuestProfileCreated(Guid guestId, Guid userId, string displayName, DateTime occurredAtUtc)
    {
        AggregateId = guestId;
        UserId = userId;
        DisplayName = displayName;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid UserId { get; init; }
    public string DisplayName { get; init; }
}

public sealed record GuestProfileUpdated : DomainEvent
{
    public GuestProfileUpdated(Guid guestId, DateTime occurredAtUtc)
    {
        AggregateId = guestId;
        OccurredAtUtc = occurredAtUtc;
    }
}

public sealed record GuestReliabilityUpdated : DomainEvent
{
    public GuestReliabilityUpdated(
        Guid guestId,
        int completedBookings,
        int lateCancellations,
        int noShows,
        DateTime occurredAtUtc)
    {
        AggregateId = guestId;
        CompletedBookings = completedBookings;
        LateCancellations = lateCancellations;
        NoShows = noShows;
        OccurredAtUtc = occurredAtUtc;
    }

    public int CompletedBookings { get; init; }
    public int LateCancellations { get; init; }
    public int NoShows { get; init; }
}

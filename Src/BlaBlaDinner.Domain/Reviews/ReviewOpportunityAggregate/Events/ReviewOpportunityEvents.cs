using BlaBlaDinner.Domain.Reviews.Events;

namespace BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.Events;

public sealed record ReviewOpportunityOpened : DomainEvent
{
    public ReviewOpportunityOpened(
        Guid opportunityId,
        Guid bookingId,
        DateTime opensAtUtc,
        DateTime closesAtUtc,
        IReadOnlyList<string> subjects,
        DateTime occurredAtUtc)
    {
        AggregateId = opportunityId;
        BookingId = bookingId;
        OpensAtUtc = opensAtUtc;
        ClosesAtUtc = closesAtUtc;
        Subjects = subjects;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid BookingId { get; init; }
    public DateTime OpensAtUtc { get; init; }
    public DateTime ClosesAtUtc { get; init; }
    public IReadOnlyList<string> Subjects { get; init; }
}

public sealed record ReviewOpportunitySlotExpired : DomainEvent
{
    public ReviewOpportunitySlotExpired(Guid opportunityId, Guid slotId, DateTime occurredAtUtc)
    {
        AggregateId = opportunityId;
        SlotId = slotId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid SlotId { get; init; }
}

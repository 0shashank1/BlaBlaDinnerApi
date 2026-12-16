using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;

/// <summary>The opportunity id equals the bookingId that produced it.</summary>
public sealed class OpportunityId : ValueObject
{
    public Guid Value { get; }
    private OpportunityId(Guid value) => Value = value;

    public static OpportunityId Create(Guid bookingId) => bookingId == Guid.Empty
        ? throw new ArgumentException("Booking id cannot be empty.", nameof(bookingId))
        : new OpportunityId(bookingId);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class SlotId : ValueObject
{
    public Guid Value { get; }
    private SlotId(Guid value) => Value = value;

    public static SlotId CreateUnique() => new(Guid.CreateVersion7());
    public static SlotId Create(Guid value) => value == Guid.Empty
        ? throw new ArgumentException("Slot id cannot be empty.", nameof(value))
        : new SlotId(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

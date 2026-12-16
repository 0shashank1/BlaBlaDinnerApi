using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;

/// <summary>The opportunity id equals the bookingId that produced it.</summary>
public sealed class OpportunityId : ValueObject
{
    public Guid Value { get; }
    private OpportunityId(Guid value) => Value = value;

    public static ErrorOr<OpportunityId> Create(Guid bookingId) => bookingId == Guid.Empty
        ? Errors.Review.Invalid("Booking id", "Booking id cannot be empty.")
        : new OpportunityId(bookingId);

    public static OpportunityId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class SlotId : ValueObject
{
    public Guid Value { get; }
    private SlotId(Guid value) => Value = value;

    public static SlotId CreateUnique() => new(Guid.CreateVersion7());

    public static ErrorOr<SlotId> Create(Guid value) => value == Guid.Empty
        ? Errors.Review.Invalid("Slot id", "Slot id cannot be empty.")
        : new SlotId(value);

    public static SlotId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

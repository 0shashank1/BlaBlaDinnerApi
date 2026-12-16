using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

/// <summary>I-BKG-1: at least one slot; the upper bound comes from the DinnerOffer.</summary>
public sealed class SlotCount : ValueObject
{
    private SlotCount(int value) => Value = value;

    public int Value { get; }

    public static ErrorOr<SlotCount> Create(int value)
    {
        if (value < 1)
        {
            return Errors.Booking.Invalid("Slot count", "Slot count must be at least 1.");
        }

        return new SlotCount(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static SlotCount Rehydrate(int value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

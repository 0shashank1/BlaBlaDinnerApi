using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>1 ≤ totalSlots ≤ 30; 1 ≤ minPerBooking ≤ maxPerBooking ≤ totalSlots.</summary>
public sealed class Capacity : ValueObject
{
    public const int MaxTotalSlots = 30;

    public int TotalSlots { get; }
    public int MinSlotsPerBooking { get; }
    public int MaxSlotsPerBooking { get; }

    private Capacity()
    {
    }

    private Capacity(int totalSlots, int minSlotsPerBooking, int maxSlotsPerBooking)
    {
        TotalSlots = totalSlots;
        MinSlotsPerBooking = minSlotsPerBooking;
        MaxSlotsPerBooking = maxSlotsPerBooking;
    }

    public static ErrorOr<Capacity> Create(int totalSlots, int minSlotsPerBooking, int maxSlotsPerBooking)
    {
        if (totalSlots < 1 || totalSlots > MaxTotalSlots)
        {
            return Errors.Dinner.Invalid("Total slots", $"Total slots must be between 1 and {MaxTotalSlots}.");
        }

        if (minSlotsPerBooking < 1)
        {
            return Errors.Dinner.Invalid("Minimum slots per booking", "Minimum slots per booking must be at least 1.");
        }

        if (maxSlotsPerBooking < minSlotsPerBooking || maxSlotsPerBooking > totalSlots)
        {
            return Errors.Dinner.Invalid(
                "Maximum slots per booking",
                "Max slots per booking must be between minSlotsPerBooking and totalSlots.");
        }

        return new Capacity(totalSlots, minSlotsPerBooking, maxSlotsPerBooking);
    }

    /// <summary>I-DIN-6: used when editing an already-published dinner.</summary>
    public ErrorOr<Capacity> WithTotalSlots(int totalSlots) =>
        Create(totalSlots, MinSlotsPerBooking, Math.Min(MaxSlotsPerBooking, totalSlots));

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return TotalSlots;
        yield return MinSlotsPerBooking;
        yield return MaxSlotsPerBooking;
    }
}

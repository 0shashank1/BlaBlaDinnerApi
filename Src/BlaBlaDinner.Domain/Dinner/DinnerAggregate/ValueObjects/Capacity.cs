using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>1 ≤ totalSlots ≤ 30; 1 ≤ minPerBooking ≤ maxPerBooking ≤ totalSlots.</summary>
public sealed class Capacity : ValueObject
{
    public const int MaxTotalSlots = 30;

    public int TotalSlots { get; }
    public int MinSlotsPerBooking { get; }
    public int MaxSlotsPerBooking { get; }

    private Capacity(int totalSlots, int minSlotsPerBooking, int maxSlotsPerBooking)
    {
        TotalSlots = totalSlots;
        MinSlotsPerBooking = minSlotsPerBooking;
        MaxSlotsPerBooking = maxSlotsPerBooking;
    }

    public static Capacity Create(int totalSlots, int minSlotsPerBooking, int maxSlotsPerBooking)
    {
        if (totalSlots < 1 || totalSlots > MaxTotalSlots)
        {
            throw new ArgumentException($"Total slots must be between 1 and {MaxTotalSlots}.", nameof(totalSlots));
        }

        if (minSlotsPerBooking < 1)
        {
            throw new ArgumentException("Minimum slots per booking must be at least 1.", nameof(minSlotsPerBooking));
        }

        if (maxSlotsPerBooking < minSlotsPerBooking || maxSlotsPerBooking > totalSlots)
        {
            throw new ArgumentException(
                "Max slots per booking must be between minSlotsPerBooking and totalSlots.",
                nameof(maxSlotsPerBooking));
        }

        return new Capacity(totalSlots, minSlotsPerBooking, maxSlotsPerBooking);
    }

    /// <summary>I-DIN-6: used when editing an already-published dinner.</summary>
    public Capacity WithTotalSlots(int totalSlots) =>
        Create(totalSlots, MinSlotsPerBooking, Math.Min(MaxSlotsPerBooking, totalSlots));

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return TotalSlots;
        yield return MinSlotsPerBooking;
        yield return MaxSlotsPerBooking;
    }
}

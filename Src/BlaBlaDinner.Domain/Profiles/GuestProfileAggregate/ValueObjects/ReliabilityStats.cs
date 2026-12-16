using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;

/// <summary>
/// Non-negative reliability counters (I-PRF-G2), changed only through reliability events (P18).
/// Immutable — each change returns a new instance.
/// </summary>
public sealed class ReliabilityStats : ValueObject
{
    public int CompletedBookings { get; }
    public int LateCancellations { get; }
    public int NoShows { get; }

    private ReliabilityStats(int completedBookings, int lateCancellations, int noShows)
    {
        CompletedBookings = completedBookings;
        LateCancellations = lateCancellations;
        NoShows = noShows;
    }

    public static ReliabilityStats Empty => new(0, 0, 0);

    public static ErrorOr<ReliabilityStats> Create(int completedBookings, int lateCancellations, int noShows)
    {
        if (completedBookings < 0 || lateCancellations < 0 || noShows < 0)
        {
            return Errors.Profile.Invalid("Reliability counters", "Reliability counters cannot be negative.");
        }

        return new ReliabilityStats(completedBookings, lateCancellations, noShows);
    }

    public ReliabilityStats RecordCompleted() => new(CompletedBookings + 1, LateCancellations, NoShows);

    public ReliabilityStats RecordLateCancellation() => new(CompletedBookings, LateCancellations + 1, NoShows);

    public ReliabilityStats RecordNoShow() => new(CompletedBookings, LateCancellations, NoShows + 1);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return CompletedBookings;
        yield return LateCancellations;
        yield return NoShows;
    }
}

using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

/// <summary>Snapshot copied at request time; later Dinner changes cannot alter the late flag.</summary>
public sealed class CancellationPolicy : ValueObject
{
    private CancellationPolicy(CancellationPolicyType type, int freeCancellationHoursBeforeStart)
    {
        Type = type;
        FreeCancellationHoursBeforeStart = freeCancellationHoursBeforeStart;
    }

    public CancellationPolicyType Type { get; }
    public int FreeCancellationHoursBeforeStart { get; }

    public static ErrorOr<CancellationPolicy> Create(
        CancellationPolicyType type, int freeCancellationHoursBeforeStart)
    {
        if (freeCancellationHoursBeforeStart < 0)
        {
            return Errors.Booking.CancellationPolicyInvalid;
        }

        return new CancellationPolicy(type, freeCancellationHoursBeforeStart);
    }

    /// <summary>I-BKG-8: evaluated strictly from the snapshot.</summary>
    public bool IsLate(DateTime utcNow, DateTime startAtUtc) =>
        utcNow > startAtUtc.AddHours(-FreeCancellationHoursBeforeStart);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Type;
        yield return FreeCancellationHoursBeforeStart;
    }
}

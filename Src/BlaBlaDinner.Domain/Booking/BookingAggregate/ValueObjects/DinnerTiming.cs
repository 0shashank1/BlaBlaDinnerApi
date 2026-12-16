using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

/// <summary>Immutable snapshot of the dinner start instant and IANA time zone.</summary>
public sealed class DinnerTiming : ValueObject
{
    private DinnerTiming(DateTime startAtUtc, string timeZone)
    {
        StartAtUtc = startAtUtc;
        TimeZone = timeZone;
    }

    public DateTime StartAtUtc { get; }
    public string TimeZone { get; }

    public static ErrorOr<DinnerTiming> Create(DateTime startAtUtc, string timeZone)
    {
        if (string.IsNullOrWhiteSpace(timeZone) || timeZone.Trim().Length > 64)
        {
            return Errors.Booking.DinnerTimingInvalid;
        }

        return new DinnerTiming(startAtUtc, timeZone.Trim());
    }

    public bool IsCancellable(DateTime utcNow) => utcNow < StartAtUtc;

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return StartAtUtc;
        yield return TimeZone;
    }
}

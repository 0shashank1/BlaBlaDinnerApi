using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>
/// I-DIN-8: startAt &lt; endAt and bookingClosesAt ≤ startAt. Instants are UTC; the IANA time
/// zone is kept for display. Publication adds the startAt ≥ now + 12h rule (I-DIN-5).
/// </summary>
public sealed class DinnerSchedule : ValueObject
{
    public DateTime StartAtUtc { get; }
    public DateTime EndAtUtc { get; }
    public string TimeZone { get; }
    public DateTime BookingClosesAtUtc { get; }

    private DinnerSchedule(
        DateTime startAtUtc,
        DateTime endAtUtc,
        string timeZone,
        DateTime bookingClosesAtUtc)
    {
        StartAtUtc = startAtUtc;
        EndAtUtc = endAtUtc;
        TimeZone = timeZone;
        BookingClosesAtUtc = bookingClosesAtUtc;
    }

    public static DinnerSchedule Create(
        DateTime startAtUtc,
        DateTime endAtUtc,
        string timeZone,
        DateTime bookingClosesAtUtc)
    {
        if (startAtUtc >= endAtUtc)
        {
            throw new ArgumentException("startAt must be before endAt.", nameof(startAtUtc));
        }

        if (bookingClosesAtUtc > startAtUtc)
        {
            throw new ArgumentException("bookingClosesAt cannot be after startAt.", nameof(bookingClosesAtUtc));
        }

        if (string.IsNullOrWhiteSpace(timeZone))
        {
            throw new ArgumentException("IANA time zone is required.", nameof(timeZone));
        }

        return new DinnerSchedule(
            startAtUtc.ToUniversalTime(),
            endAtUtc.ToUniversalTime(),
            timeZone.Trim(),
            bookingClosesAtUtc.ToUniversalTime());
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return StartAtUtc;
        yield return EndAtUtc;
        yield return TimeZone;
        yield return BookingClosesAtUtc;
    }
}

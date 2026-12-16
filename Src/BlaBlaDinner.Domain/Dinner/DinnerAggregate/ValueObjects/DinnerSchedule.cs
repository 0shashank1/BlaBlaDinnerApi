using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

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

    public static ErrorOr<DinnerSchedule> Create(
        DateTime startAtUtc,
        DateTime endAtUtc,
        string timeZone,
        DateTime bookingClosesAtUtc)
    {
        if (startAtUtc >= endAtUtc)
        {
            return Errors.Dinner.Invalid("startAt", "startAt must be before endAt.");
        }

        if (bookingClosesAtUtc > startAtUtc)
        {
            return Errors.Dinner.Invalid("bookingClosesAt", "bookingClosesAt cannot be after startAt.");
        }

        if (string.IsNullOrWhiteSpace(timeZone))
        {
            return Errors.Dinner.Required("IANA time zone");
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

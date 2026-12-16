using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

public sealed class Decision : ValueObject
{
    private Decision(DateTime decidedAtUtc, DecisionBy decidedBy, string? reason)
    {
        DecidedAtUtc = decidedAtUtc;
        DecidedBy = decidedBy;
        Reason = reason;
    }

    public DateTime DecidedAtUtc { get; }
    public DecisionBy DecidedBy { get; }
    public string? Reason { get; }

    public static ErrorOr<Decision> Create(DateTime decidedAtUtc, DecisionBy decidedBy, string? reason = null)
    {
        if (reason?.Length > 1000)
        {
            return Errors.Booking.Invalid("Decision reason", "Decision reason cannot exceed 1000 characters.");
        }

        return new Decision(decidedAtUtc, decidedBy, string.IsNullOrWhiteSpace(reason) ? null : reason.Trim());
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return DecidedAtUtc;
        yield return DecidedBy;
        yield return Reason ?? string.Empty;
    }
}

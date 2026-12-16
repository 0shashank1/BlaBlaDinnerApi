using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

public sealed class CancellationInfo : ValueObject
{
    private CancellationInfo(
        DateTime cancelledAtUtc, DecisionBy cancelledBy, string? reason, bool late)
    {
        CancelledAtUtc = cancelledAtUtc;
        CancelledBy = cancelledBy;
        Reason = reason;
        Late = late;
    }

    public DateTime CancelledAtUtc { get; }
    public DecisionBy CancelledBy { get; }
    public string? Reason { get; }
    public bool Late { get; }

    public static ErrorOr<CancellationInfo> Create(
        DateTime cancelledAtUtc, DecisionBy cancelledBy, string? reason, bool late)
    {
        if (reason?.Length > 1000)
        {
            return Errors.Booking.Invalid("Cancellation reason", "Cancellation reason cannot exceed 1000 characters.");
        }

        return new CancellationInfo(
            cancelledAtUtc,
            cancelledBy,
            string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            late);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return CancelledAtUtc;
        yield return CancelledBy;
        yield return Reason ?? string.Empty;
        yield return Late;
    }
}

using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

/// <summary>Bounds a REQUIRES_APPROVAL hold; the system expires the booking at this instant.</summary>
public sealed class ApprovalDeadline : ValueObject
{
    private ApprovalDeadline(DateTime expiresAtUtc) => ExpiresAtUtc = expiresAtUtc;

    public DateTime ExpiresAtUtc { get; }

    public static ErrorOr<ApprovalDeadline> Create(DateTime expiresAtUtc, DateTime utcNow)
    {
        if (expiresAtUtc <= utcNow)
        {
            return Errors.Booking.ApprovalDeadlineInvalid;
        }

        return new ApprovalDeadline(expiresAtUtc);
    }

    public bool HasPassed(DateTime utcNow) => utcNow >= ExpiresAtUtc;

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static ApprovalDeadline Rehydrate(DateTime expiresAtUtc) => new(expiresAtUtc);

    public override IEnumerable<object> GetEqualityComponents() { yield return ExpiresAtUtc; }
}

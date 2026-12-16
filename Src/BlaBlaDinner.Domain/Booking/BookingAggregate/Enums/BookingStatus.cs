using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;

public sealed class BookingStatus : Enumeration
{
    public static readonly BookingStatus Requested = new(1, "REQUESTED");
    public static readonly BookingStatus PendingHostApproval = new(2, "PENDING_HOST_APPROVAL");
    public static readonly BookingStatus Confirmed = new(3, "CONFIRMED");
    public static readonly BookingStatus Rejected = new(4, "REJECTED");
    public static readonly BookingStatus Expired = new(5, "EXPIRED");
    public static readonly BookingStatus CancelledByGuest = new(6, "CANCELLED_BY_GUEST");
    public static readonly BookingStatus CancelledByHost = new(7, "CANCELLED_BY_HOST");
    public static readonly BookingStatus NoShow = new(8, "NO_SHOW");
    public static readonly BookingStatus Completed = new(9, "COMPLETED");

    private BookingStatus(int id, string name) : base(id, name) { }

    public bool IsTerminal =>
        this == Rejected || this == Expired || this == CancelledByGuest ||
        this == CancelledByHost || this == NoShow || this == Completed;

    public bool IsActive =>
        this == Requested || this == PendingHostApproval || this == Confirmed;
}

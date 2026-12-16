using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;

/// <summary>Snapshot of the Dinner booking mode; no cross-context entity dependence.</summary>
public sealed class BookingMode : Enumeration
{
    public static readonly BookingMode Instant = new(1, "INSTANT");
    public static readonly BookingMode RequiresApproval = new(2, "REQUIRES_APPROVAL");

    private BookingMode(int id, string name) : base(id, name) { }
}

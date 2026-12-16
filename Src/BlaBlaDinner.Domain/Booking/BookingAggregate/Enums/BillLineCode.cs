using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;

public sealed class BillLineCode : Enumeration
{
    public static readonly BillLineCode Seat = new(1, "SEAT");
    public static readonly BillLineCode PlatformFee = new(2, "PLATFORM_FEE");
    public static readonly BillLineCode Tax = new(3, "TAX");
    public static readonly BillLineCode Total = new(4, "TOTAL");
    public static readonly BillLineCode LateCancellationNote = new(5, "LATE_CANCELLATION_NOTE");

    private BillLineCode(int id, string name) : base(id, name) { }
}

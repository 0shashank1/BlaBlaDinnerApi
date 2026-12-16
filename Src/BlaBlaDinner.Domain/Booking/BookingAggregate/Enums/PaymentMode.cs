using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;

/// <summary>Payments are out of scope: every bill is settled offline on arrival.</summary>
public sealed class PaymentMode : Enumeration
{
    public static readonly PaymentMode PayOnArrival = new(1, "PAY_ON_ARRIVAL");

    private PaymentMode(int id, string name) : base(id, name) { }
}

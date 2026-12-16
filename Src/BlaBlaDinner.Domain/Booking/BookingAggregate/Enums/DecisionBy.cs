using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;

/// <summary>Who produced a decision or cancellation, stored as SYSTEM / HOST / GUEST.</summary>
public sealed class DecisionBy : Enumeration
{
    public static readonly DecisionBy System = new(1, "SYSTEM");
    public static readonly DecisionBy Host = new(2, "HOST");
    public static readonly DecisionBy Guest = new(3, "GUEST");

    private DecisionBy(int id, string name) : base(id, name) { }
}

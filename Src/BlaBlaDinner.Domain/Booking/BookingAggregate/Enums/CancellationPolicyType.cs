using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;

/// <summary>Snapshot of the Dinner cancellation policy type (I-BKG-8).</summary>
public sealed class CancellationPolicyType : Enumeration
{
    public static readonly CancellationPolicyType Flexible = new(1, "FLEXIBLE");
    public static readonly CancellationPolicyType Moderate = new(2, "MODERATE");
    public static readonly CancellationPolicyType Strict = new(3, "STRICT");

    private CancellationPolicyType(int id, string name) : base(id, name) { }
}

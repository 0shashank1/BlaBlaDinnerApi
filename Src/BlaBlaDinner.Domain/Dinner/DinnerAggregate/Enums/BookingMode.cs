using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;

public sealed class BookingMode : Enumeration
{
    public static readonly BookingMode Instant = new(1, "INSTANT");
    public static readonly BookingMode RequiresApproval = new(2, "REQUIRES_APPROVAL");

    private BookingMode(int id, string name) : base(id, name) { }
}

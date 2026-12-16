using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;

public sealed class DinnerStatus : Enumeration
{
    public static readonly DinnerStatus Draft = new(1, "DRAFT");
    public static readonly DinnerStatus Published = new(2, "PUBLISHED");
    public static readonly DinnerStatus BookingClosed = new(3, "BOOKING_CLOSED");
    public static readonly DinnerStatus Cancelled = new(4, "CANCELLED");
    public static readonly DinnerStatus Completed = new(5, "COMPLETED");

    private DinnerStatus(int id, string name) : base(id, name) { }
}

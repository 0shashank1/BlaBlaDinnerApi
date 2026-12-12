using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.DinnerAggregate.Enums;



public sealed class ReservationStatus : Enumeration
{
    public static readonly ReservationStatus Pending = new(1, nameof(Pending));
    public static readonly ReservationStatus Confirmed = new(2, nameof(Confirmed));
    public static readonly ReservationStatus Cancelled = new(3, nameof(Cancelled));

    private ReservationStatus(int id, string name) : base(id, name)
    {
    }
}

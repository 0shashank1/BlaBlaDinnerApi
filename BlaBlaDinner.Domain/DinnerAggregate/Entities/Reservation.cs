using BlaBlaDinner.Domain.BillAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.DinnerAggregate.Entities;


public sealed class Reservation : Entity<ReservationId>
{

    private Reservation(ReservationId id,
        int guestCount,
        ReservationStatus reservationStatus,
        GuestId guestId,
        BillId? billId,
        DateTime? arrivalDateTime,
        DateTime createdDateTime,
        DateTime updatedDateTime
        ) : base(id)
        {
            GuestCount = guestCount;
            ReservationStatus = reservationStatus;
            GuestId = guestId;
            BillId = billId;
            ArrivalDateTime  = arrivalDateTime;
            CreatedDateTime = createdDateTime;
            UpdatedDateTime = updatedDateTime;
        }
    public int GuestCount { get; }

    public ReservationStatus ReservationStatus { get; }

    public GuestId GuestId { get; }

    public BillId? BillId { get; }

    public DateTime? ArrivalDateTime { get; }

    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }

    public static Reservation Create(int guestCount, GuestId guestId)
    {
        return new Reservation(
            ReservationId.CreateUnique(),
            guestCount,
            ReservationStatus.Pending,
            guestId,
            null,
            null,
            DateTime.UtcNow,
            DateTime.UtcNow
        );
    }

}

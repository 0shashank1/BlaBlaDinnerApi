using BlaBlaDinner.Domain.Bill.ValueObjects;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Dinner.Enums;
using BlaBlaDinner.Domain.Dinner.ValueObjects;
using BlaBlaDinner.Domain.Guest.ValueObjects;

namespace BlaBlaDinner.Domain.Dinner.Entities;


public sealed class Reservation : Entity<ReservationId>
{
    public Reservation(ReservationId id) : base(id)
    {
    }

    public int GuestCount { get; }

    public ReservationStatus ReservationStatus { get; }

    public GuestId GuestId { get; }

    public BillId BillId { get; }

    public DateTime? ArrivalDateTime { get; }

    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }



}

//
//
// {
//     "id": { "value": "00000000-0000-0000-0000-000000000000" },
//     "guestCount": 2,
//     "reservationStatus": "Reserved", // PendingGuestConfirmation, Reserved, Cancelled
//     "guestId": { "value": "00000000-0000-0000-0000-000000000000" },
//     "billId": { "value": "00000000-0000-0000-0000-000000000000 }",
//     "arrivalDateTime": null,
//     "createdDateTime": "2020-01-01T00:00:00.0000000Z",
//     "updatedDateTime": "2020-01-01T00:00:00.0000000Z"
// }

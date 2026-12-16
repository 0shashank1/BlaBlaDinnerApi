namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;

/// <summary>Reasons published in SeatsReservationRejected (see Dinner Aggregate §5).</summary>
public enum ReservationRejectionReason
{
    SoldOut,
    BookingClosed,
    PriceChanged,
    DinnerNotAvailable
}

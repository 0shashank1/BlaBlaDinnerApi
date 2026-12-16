using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.Booking;

/// <summary>Read-side port for the local DinnerOffer replica used by quote and request.</summary>
public interface IDinnerOfferQuery
{
    Task<DinnerOffer?> GetAsync(DinnerId dinnerId, CancellationToken cancellationToken = default);
}

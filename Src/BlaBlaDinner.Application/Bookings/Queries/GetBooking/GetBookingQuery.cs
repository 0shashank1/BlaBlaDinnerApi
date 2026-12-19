using BlaBlaDinner.Domain.Booking.BookingAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Queries.GetBooking;

public record GetBookingQuery(Guid ActorUserId, Guid BookingId) : IRequest<ErrorOr<Booking>>;

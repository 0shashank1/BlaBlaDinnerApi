using BlaBlaDinner.Domain.Booking.BookingAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Commands.CancelBookingByGuest;

public record CancelBookingByGuestCommand(Guid ActorUserId, Guid BookingId, string? Reason) : IRequest<ErrorOr<Booking>>;

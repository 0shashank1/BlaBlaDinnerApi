using BlaBlaDinner.Domain.Booking.BookingAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Commands.RejectBooking;

public record RejectBookingCommand(
    Guid ActorUserId,
    Guid BookingId,
    string? Reason) : IRequest<ErrorOr<Booking>>;

using BlaBlaDinner.Domain.Booking.BookingAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Commands.ApproveBooking;

public record ApproveBookingCommand(
    Guid ActorUserId,
    Guid BookingId,
    string? Reason) : IRequest<ErrorOr<Booking>>;

using BlaBlaDinner.Domain.Booking.BookingAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Commands.RecordNoShow;

public record RecordNoShowCommand(Guid ActorUserId, Guid BookingId)
    : IRequest<ErrorOr<Booking>>;

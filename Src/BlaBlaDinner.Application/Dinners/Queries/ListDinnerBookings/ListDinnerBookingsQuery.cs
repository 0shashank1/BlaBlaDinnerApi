using BlaBlaDinner.Domain.Booking.BookingAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Queries.ListDinnerBookings;

public record ListDinnerBookingsQuery(Guid ActorUserId, Guid DinnerId)
    : IRequest<ErrorOr<IReadOnlyList<Booking>>>;

using BlaBlaDinner.Domain.Booking.BookingAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Queries.ListMyBookings;

public record ListMyBookingsQuery(Guid ActorUserId) : IRequest<ErrorOr<IReadOnlyList<Booking>>>;

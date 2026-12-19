using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Queries.ListMyBookings;

public class ListMyBookingsQueryHandler(IBookingRepository bookingRepository)
    : IRequestHandler<ListMyBookingsQuery, ErrorOr<IReadOnlyList<Booking>>>
{
    public async Task<ErrorOr<IReadOnlyList<Booking>>> Handle(ListMyBookingsQuery request, CancellationToken cancellationToken)
    {
        var guestId = GuestId.Create(request.ActorUserId);
        if (guestId.IsError) return guestId.Errors;
        var bookings = await bookingRepository.ListByGuestAsync(guestId.Value, cancellationToken);
        return bookings.ToList();
    }
}

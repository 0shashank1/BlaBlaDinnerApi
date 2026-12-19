using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Errors;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Queries.GetBooking;

public class GetBookingQueryHandler(IBookingRepository bookingRepository)
    : IRequestHandler<GetBookingQuery, ErrorOr<Booking>>
{
    public async Task<ErrorOr<Booking>> Handle(GetBookingQuery request, CancellationToken cancellationToken)
    {
        var bookingId = BookingId.Create(request.BookingId);
        if (bookingId.IsError) return bookingId.Errors;
        var booking = await bookingRepository.FindByIdAsync(bookingId.Value, cancellationToken);
        if (booking is null) return Errors.Common.NotFound("Booking.NotFound", "Booking was not found.");

        if (booking.GuestId.Value != request.ActorUserId && booking.HostId.Value != request.ActorUserId)
            return Errors.Common.Forbidden("Booking.Forbidden", "You are not allowed to view this booking.");

        return booking;
    }
}

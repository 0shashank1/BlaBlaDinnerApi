using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;
using MediatR;
using BookingDinnerId = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.DinnerId;

namespace BlaBlaDinner.Application.Dinners.Queries.ListDinnerBookings;

public class ListDinnerBookingsQueryHandler(
    IDinnerRepository dinnerRepository,
    IBookingRepository bookingRepository)
    : IRequestHandler<ListDinnerBookingsQuery, ErrorOr<IReadOnlyList<Booking>>>
{
    public async Task<ErrorOr<IReadOnlyList<Booking>>> Handle(
        ListDinnerBookingsQuery request,
        CancellationToken cancellationToken)
    {
        var dinnerId = DinnerId.Create(request.DinnerId);
        if (dinnerId.IsError) return dinnerId.Errors;

        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null)
        {
            return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");
        }

        if (dinner.HostId.Value != request.ActorUserId)
        {
            return Errors.Dinner.NotOwner;
        }

        var bookings = await bookingRepository.ListByDinnerAsync(
            BookingDinnerId.Rehydrate(dinnerId.Value.Value), cancellationToken);
        return bookings.OrderByDescending(booking => booking.CreatedAtUtc).ToList();
    }
}

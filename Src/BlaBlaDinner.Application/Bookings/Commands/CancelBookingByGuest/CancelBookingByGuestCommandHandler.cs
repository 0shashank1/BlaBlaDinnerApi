using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Errors;
using ErrorOr;
using MediatR;
using DinnerIdVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.DinnerId;
using DinnerBookingId = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.BookingId;

namespace BlaBlaDinner.Application.Bookings.Commands.CancelBookingByGuest;

public class CancelBookingByGuestCommandHandler(
    IBookingRepository bookingRepository,
    IDinnerRepository dinnerRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<CancelBookingByGuestCommand, ErrorOr<Booking>>
{
    public async Task<ErrorOr<Booking>> Handle(CancelBookingByGuestCommand request, CancellationToken cancellationToken)
    {
        var bookingId = BookingId.Create(request.BookingId);
        if (bookingId.IsError) return bookingId.Errors;
        var booking = await bookingRepository.FindByIdAsync(bookingId.Value, cancellationToken);
        if (booking is null) return Errors.Common.NotFound("Booking.NotFound", "Booking was not found.");
        var expectedBookingVersion = booking.Version;

        var dinnerId = DinnerIdVo.Create(booking.DinnerId.Value);
        if (dinnerId.IsError) return dinnerId.Errors;
        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null) return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");
        var expectedDinnerVersion = dinner.Version;

        var cancel = booking.CancelByGuest(request.ActorUserId, dateTimeProvider.UtcNow, request.Reason);
        if (cancel.IsError) return cancel.Errors;

        // Release reserved seats in Dinner inventory.
        dinner.ReleaseSeats(DinnerBookingId.Rehydrate(booking.Id.Value), dateTimeProvider.UtcNow);

        await bookingRepository.SaveAsync(booking, expectedBookingVersion, cancellationToken);
        await dinnerRepository.SaveAsync(dinner, expectedDinnerVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return booking;
    }
}

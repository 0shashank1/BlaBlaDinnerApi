using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Errors;
using ErrorOr;
using MediatR;
using DinnerIdVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.DinnerId;
using DinnerBookingId = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.BookingId;

namespace BlaBlaDinner.Application.Bookings.Commands.RejectBooking;

/// <summary>
/// Host rejection is terminal for the booking and returns its reserved seats to Dinner inventory.
/// </summary>
public class RejectBookingCommandHandler(
    IBookingRepository bookingRepository,
    IDinnerRepository dinnerRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<RejectBookingCommand, ErrorOr<Booking>>
{
    public async Task<ErrorOr<Booking>> Handle(
        RejectBookingCommand request,
        CancellationToken cancellationToken)
    {
        var bookingId = BookingId.Create(request.BookingId);
        if (bookingId.IsError) return bookingId.Errors;

        var booking = await bookingRepository.FindByIdAsync(bookingId.Value, cancellationToken);
        if (booking is null)
        {
            return Errors.Common.NotFound("Booking.NotFound", "Booking was not found.");
        }

        var expectedBookingVersion = booking.Version;

        var dinnerId = DinnerIdVo.Create(booking.DinnerId.Value);
        if (dinnerId.IsError) return dinnerId.Errors;
        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null)
        {
            return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");
        }

        var expectedDinnerVersion = dinner.Version;
        var utcNow = dateTimeProvider.UtcNow;

        var reject = booking.Reject(
            request.Reason ?? string.Empty, DecisionBy.Host, request.ActorUserId, utcNow);
        if (reject.IsError) return reject.Errors;

        dinner.ReleaseSeats(DinnerBookingId.Rehydrate(booking.Id.Value), utcNow);

        await bookingRepository.SaveAsync(booking, expectedBookingVersion, cancellationToken);
        await dinnerRepository.SaveAsync(dinner, expectedDinnerVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return booking;
    }
}

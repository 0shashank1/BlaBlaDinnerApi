using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Errors;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Commands.ApproveBooking;

/// <summary>
/// I-BKG-3: only the dinner's host may confirm a pending request. Reserved seats stay allocated.
/// </summary>
public class ApproveBookingCommandHandler(
    IBookingRepository bookingRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<ApproveBookingCommand, ErrorOr<Booking>>
{
    public async Task<ErrorOr<Booking>> Handle(
        ApproveBookingCommand request,
        CancellationToken cancellationToken)
    {
        var bookingId = BookingId.Create(request.BookingId);
        if (bookingId.IsError) return bookingId.Errors;

        var booking = await bookingRepository.FindByIdAsync(bookingId.Value, cancellationToken);
        if (booking is null)
        {
            return Errors.Common.NotFound("Booking.NotFound", "Booking was not found.");
        }

        var expectedVersion = booking.Version;
        var confirm = booking.Confirm(
            DecisionBy.Host, request.ActorUserId, dateTimeProvider.UtcNow, request.Reason);
        if (confirm.IsError) return confirm.Errors;

        await bookingRepository.SaveAsync(booking, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return booking;
    }
}

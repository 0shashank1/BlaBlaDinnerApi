using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Errors;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Commands.RecordNoShow;

/// <summary>
/// A no-show is terminal and deliberately does not open a host-to-guest review slot (I-REV-1).
/// Seats remain consumed: the guest was confirmed for them.
/// </summary>
public class RecordNoShowCommandHandler(
    IBookingRepository bookingRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<RecordNoShowCommand, ErrorOr<Booking>>
{
    public async Task<ErrorOr<Booking>> Handle(
        RecordNoShowCommand request,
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
        var result = booking.RecordNoShow(request.ActorUserId, dateTimeProvider.UtcNow);
        if (result.IsError) return result.Errors;

        await bookingRepository.SaveAsync(booking, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return booking;
    }
}

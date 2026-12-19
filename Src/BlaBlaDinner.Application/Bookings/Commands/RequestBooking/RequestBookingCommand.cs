using BlaBlaDinner.Domain.Booking.BookingAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Commands.RequestBooking;

public record RequestBookingCommand(
    Guid ActorUserId,
    Guid DinnerId,
    int Slots,
    int QuotedPricingVersion,
    List<RequestBookingAttendeeCommand>? Attendees,
    string? GuestNote) : IRequest<ErrorOr<Booking>>;

public record RequestBookingAttendeeCommand(string DisplayName, string? DietaryNote, bool IsPrimary);

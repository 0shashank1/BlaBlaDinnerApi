using BlaBlaDinner.Domain.Booking.BookingAggregate.Services;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Queries.GetBookingQuote;

public record GetBookingQuoteQuery(Guid DinnerId, int Slots) : IRequest<ErrorOr<GetBookingQuoteResult>>;
public record GetBookingQuoteResult(Guid DinnerId, int Slots, int PricingVersion, PriceQuote Quote);

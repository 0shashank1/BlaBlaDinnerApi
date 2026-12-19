using BlaBlaDinner.Application.Bookings.Common;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Bookings.Queries.GetBookingQuote;

public class GetBookingQuoteQueryHandler(
    IDinnerRepository dinnerRepository,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<GetBookingQuoteQuery, ErrorOr<GetBookingQuoteResult>>
{
    public async Task<ErrorOr<GetBookingQuoteResult>> Handle(GetBookingQuoteQuery request, CancellationToken cancellationToken)
    {
        var dinnerId = DinnerId.Create(request.DinnerId);
        if (dinnerId.IsError) return dinnerId.Errors;

        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null) return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");

        var offer = BookingHelpers.ToOffer(dinner);
        if (offer.IsError) return offer.Errors;

        var quote = PricingService.Quote(offer.Value, request.Slots, new PricingConfiguration(0.10m, 0.05m), dateTimeProvider.UtcNow);
        if (quote.IsError) return quote.Errors;

        return new GetBookingQuoteResult(dinner.Id.Value, request.Slots, offer.Value.PricingVersion, quote.Value);
    }
}

using FluentValidation;

namespace BlaBlaDinner.Application.Bookings.Queries.GetBookingQuote;

public class GetBookingQuoteQueryValidator : AbstractValidator<GetBookingQuoteQuery>
{
    public GetBookingQuoteQueryValidator()
    {
        RuleFor(x => x.DinnerId).NotEmpty();
        RuleFor(x => x.Slots).GreaterThan(0);
    }
}

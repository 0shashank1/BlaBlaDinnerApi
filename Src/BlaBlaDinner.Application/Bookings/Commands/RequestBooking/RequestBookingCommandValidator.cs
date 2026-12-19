using FluentValidation;

namespace BlaBlaDinner.Application.Bookings.Commands.RequestBooking;

public class RequestBookingCommandValidator : AbstractValidator<RequestBookingCommand>
{
    public RequestBookingCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.DinnerId).NotEmpty();
        RuleFor(x => x.Slots).GreaterThan(0);
        RuleFor(x => x.QuotedPricingVersion).GreaterThan(0);
        RuleForEach(x => x.Attendees).ChildRules(a =>
        {
            a.RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        });
    }
}

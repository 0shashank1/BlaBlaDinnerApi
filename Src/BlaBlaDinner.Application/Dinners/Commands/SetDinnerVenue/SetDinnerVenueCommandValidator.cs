using FluentValidation;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerVenue;

public class SetDinnerVenueCommandValidator : AbstractValidator<SetDinnerVenueCommand>
{
    public SetDinnerVenueCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.DinnerId).NotEmpty();
        RuleFor(x => x.Line1).NotEmpty();
        RuleFor(x => x.City).NotEmpty();
        RuleFor(x => x.CountryCode).NotEmpty().Length(2);
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
    }
}

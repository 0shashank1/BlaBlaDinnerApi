using FluentValidation;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerCapacityAndPrice;

public class SetDinnerCapacityAndPriceCommandValidator : AbstractValidator<SetDinnerCapacityAndPriceCommand>
{
    public SetDinnerCapacityAndPriceCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.DinnerId).NotEmpty();
        RuleFor(x => x.TotalSlots).GreaterThan(0);
        RuleFor(x => x.MinSlotsPerBooking).GreaterThan(0);
        RuleFor(x => x.MaxSlotsPerBooking).GreaterThan(0);
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Currency).NotEmpty().Length(3);
    }
}

using FluentValidation;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerPolicies;

public class SetDinnerPoliciesCommandValidator : AbstractValidator<SetDinnerPoliciesCommand>
{
    public SetDinnerPoliciesCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.DinnerId).NotEmpty();
        RuleFor(x => x.BookingMode).NotEmpty();
        RuleFor(x => x.CancellationPolicyType).NotEmpty();
        RuleFor(x => x.FreeCancellationHoursBeforeStart).GreaterThanOrEqualTo(0);
    }
}

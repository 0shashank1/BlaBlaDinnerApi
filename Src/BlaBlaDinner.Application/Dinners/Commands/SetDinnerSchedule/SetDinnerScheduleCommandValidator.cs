using FluentValidation;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerSchedule;

public class SetDinnerScheduleCommandValidator : AbstractValidator<SetDinnerScheduleCommand>
{
    public SetDinnerScheduleCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.DinnerId).NotEmpty();
        RuleFor(x => x.TimeZone).NotEmpty();
    }
}

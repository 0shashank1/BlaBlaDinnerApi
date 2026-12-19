using FluentValidation;

namespace BlaBlaDinner.Application.Admin.Commands.SuspendUser;

public class SuspendUserCommandValidator : AbstractValidator<SuspendUserCommand>
{
    public SuspendUserCommandValidator()
    {
        RuleFor(command => command.ActorUserId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.Reason)
            .NotEmpty()
            .MaximumLength(500)
            .WithMessage("Reason must be between 1 and 500 characters.");
    }
}

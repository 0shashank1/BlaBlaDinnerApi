using FluentValidation;

namespace BlaBlaDinner.Application.Admin.Commands.VerifyHost;

public class VerifyHostCommandValidator : AbstractValidator<VerifyHostCommand>
{
    public VerifyHostCommandValidator()
    {
        RuleFor(command => command.ActorUserId).NotEmpty();
        RuleFor(command => command.HostId).NotEmpty();
        RuleFor(command => command.Reason)
            .MaximumLength(500)
            .When(command => command.Reason is not null)
            .WithMessage("Reason must be at most 500 characters.");
    }
}

using FluentValidation;

namespace BlaBlaDinner.Application.Admin.Commands.ReinstateUser;

public class ReinstateUserCommandValidator : AbstractValidator<ReinstateUserCommand>
{
    public ReinstateUserCommandValidator()
    {
        RuleFor(command => command.ActorUserId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
    }
}

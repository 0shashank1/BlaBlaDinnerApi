using FluentValidation;

namespace BlaBlaDinner.Application.Admin.Commands.GrantAdminRole;

public class GrantAdminRoleCommandValidator : AbstractValidator<GrantAdminRoleCommand>
{
    public GrantAdminRoleCommandValidator()
    {
        RuleFor(command => command.ActorUserId).NotEmpty();
        RuleFor(command => command.UserId).NotEmpty();
        RuleFor(command => command.Reason)
            .MaximumLength(500)
            .When(command => command.Reason is not null)
            .WithMessage("Reason must be at most 500 characters.");
    }
}

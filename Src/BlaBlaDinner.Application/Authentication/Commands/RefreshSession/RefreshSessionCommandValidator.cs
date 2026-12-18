using FluentValidation;

namespace BlaBlaDinner.Application.Authentication.Commands.RefreshSession;

public class RefreshSessionCommandValidator : AbstractValidator<RefreshSessionCommand>
{
    public RefreshSessionCommandValidator()
    {
        RuleFor(x => x.UserId.Value).NotEmpty();
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

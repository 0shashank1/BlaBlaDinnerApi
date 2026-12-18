using FluentValidation;

namespace BlaBlaDinner.Application.Authentication.Commands.Logout;

public class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.UserId.Value).NotEmpty();
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

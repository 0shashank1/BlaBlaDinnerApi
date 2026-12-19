using FluentValidation;

namespace BlaBlaDinner.Application.Dinners.Commands.DraftDinner;

public class DraftDinnerCommandValidator : AbstractValidator<DraftDinnerCommand>
{
    public DraftDinnerCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.MenuId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
    }
}

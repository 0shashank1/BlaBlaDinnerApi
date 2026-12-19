using FluentValidation;

namespace BlaBlaDinner.Application.Menus.Commands.AddMenuSection;

public class AddMenuSectionCommandValidator : AbstractValidator<AddMenuSectionCommand>
{
    public AddMenuSectionCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.MenuId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty();
    }
}

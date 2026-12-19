using FluentValidation;

namespace BlaBlaDinner.Application.Menus.Commands.RemoveMenuItem;

public class RemoveMenuItemCommandValidator : AbstractValidator<RemoveMenuItemCommand>
{
    public RemoveMenuItemCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.MenuId).NotEmpty();
        RuleFor(x => x.SectionId).NotEmpty();
        RuleFor(x => x.ItemId).NotEmpty();
    }
}

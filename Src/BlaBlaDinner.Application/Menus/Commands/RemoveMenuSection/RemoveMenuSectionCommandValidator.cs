using FluentValidation;

namespace BlaBlaDinner.Application.Menus.Commands.RemoveMenuSection;

public class RemoveMenuSectionCommandValidator : AbstractValidator<RemoveMenuSectionCommand>
{
    public RemoveMenuSectionCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.MenuId).NotEmpty();
        RuleFor(x => x.SectionId).NotEmpty();
    }
}

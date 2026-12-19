using FluentValidation;

namespace BlaBlaDinner.Application.Menus.Commands.UpdateMenuSection;

public class UpdateMenuSectionCommandValidator : AbstractValidator<UpdateMenuSectionCommand>
{
    public UpdateMenuSectionCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.MenuId).NotEmpty();
        RuleFor(x => x.SectionId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty();
    }
}

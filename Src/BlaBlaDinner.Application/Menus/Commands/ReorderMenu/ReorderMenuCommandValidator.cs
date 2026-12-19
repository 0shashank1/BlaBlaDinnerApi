using FluentValidation;

namespace BlaBlaDinner.Application.Menus.Commands.ReorderMenu;

public class ReorderMenuCommandValidator : AbstractValidator<ReorderMenuCommand>
{
    public ReorderMenuCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.MenuId).NotEmpty();
        RuleFor(x => x.SectionOrder).NotNull();
        RuleFor(x => x.ItemOrder).NotNull();
    }
}

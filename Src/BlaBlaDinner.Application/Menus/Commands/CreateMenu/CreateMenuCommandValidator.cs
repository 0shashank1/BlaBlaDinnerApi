using FluentValidation;

namespace BlaBlaDinner.Application.Menus.Commands.CreateMenu;

public class CreateMenuCommandValidator : AbstractValidator<CreateMenuCommand>
{
    public CreateMenuCommandValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Sections).NotNull();
        RuleForEach(x => x.Sections).ChildRules(section =>
        {
            section.RuleFor(s => s.Name).NotEmpty();
            section.RuleFor(s => s.Items).NotNull();
            section.RuleForEach(s => s.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.Name).NotEmpty();
            });
        });
    }
}

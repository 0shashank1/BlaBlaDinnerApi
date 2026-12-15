using BlaBlaDinner.Domain.MenuAggregate;
using ErrorOr;
using FluentValidation;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.CreateMenu;

public class CreateMenuCommandValidator : AbstractValidator<CreateMenuCommand>
{
    public CreateMenuCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.Sections).NotEmpty();


    }
}

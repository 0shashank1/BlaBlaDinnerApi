using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.AddMenuItem;

public record AddMenuItemCommand(
    Guid ActorUserId,
    Guid MenuId,
    Guid SectionId,
    string Name,
    string? Description,
    List<string>? DietaryTags,
    List<string>? Allergens,
    string? SpiceLevel) : IRequest<ErrorOr<Menu>>;

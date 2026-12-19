using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.UpdateMenuItem;

public record UpdateMenuItemCommand(
    Guid ActorUserId,
    Guid MenuId,
    Guid SectionId,
    Guid ItemId,
    string Name,
    string? Description,
    List<string>? DietaryTags,
    List<string>? Allergens,
    string? SpiceLevel) : IRequest<ErrorOr<Menu>>;

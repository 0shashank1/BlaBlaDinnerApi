using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.CreateMenu;

public record CreateMenuCommand(
    Guid ActorUserId,
    string? HostId,
    string Title,
    string? Description,
    string? Cuisine,
    List<CreateMenuSectionCommand> Sections) : IRequest<ErrorOr<Menu>>;

public record CreateMenuSectionCommand(
    string Name,
    string? CourseType,
    string? Description,
    List<CreateMenuItemCommand> Items);

public record CreateMenuItemCommand(
    string Name,
    string? Description,
    List<string>? DietaryTags,
    List<string>? Allergens,
    string? SpiceLevel);

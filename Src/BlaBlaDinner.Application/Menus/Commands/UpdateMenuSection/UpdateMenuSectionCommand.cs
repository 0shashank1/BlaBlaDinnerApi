using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.UpdateMenuSection;

public record UpdateMenuSectionCommand(
    Guid ActorUserId,
    Guid MenuId,
    Guid SectionId,
    string Name,
    string? Description) : IRequest<ErrorOr<Menu>>;

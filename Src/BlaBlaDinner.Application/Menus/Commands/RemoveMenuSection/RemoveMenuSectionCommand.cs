using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.RemoveMenuSection;

public record RemoveMenuSectionCommand(Guid ActorUserId, Guid MenuId, Guid SectionId) : IRequest<ErrorOr<Menu>>;

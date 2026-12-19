using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.RemoveMenuItem;

public record RemoveMenuItemCommand(Guid ActorUserId, Guid MenuId, Guid SectionId, Guid ItemId) : IRequest<ErrorOr<Menu>>;

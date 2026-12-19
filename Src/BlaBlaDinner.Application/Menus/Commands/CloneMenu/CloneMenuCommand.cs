using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.CloneMenu;

public record CloneMenuCommand(Guid ActorUserId, Guid MenuId) : IRequest<ErrorOr<Menu>>;

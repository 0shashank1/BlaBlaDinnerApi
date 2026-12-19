using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.ActivateMenu;

public record ActivateMenuCommand(Guid ActorUserId, Guid MenuId) : IRequest<ErrorOr<Menu>>;

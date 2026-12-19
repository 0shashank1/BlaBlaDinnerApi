using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Queries.GetMenu;

public record GetMenuQuery(Guid ActorUserId, Guid MenuId) : IRequest<ErrorOr<Menu>>;

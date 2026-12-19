using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Queries.ListMenus;

public record ListMenusQuery(Guid ActorUserId) : IRequest<ErrorOr<IReadOnlyList<Menu>>>;

using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.ReorderMenu;

public record ReorderMenuCommand(
    Guid ActorUserId,
    Guid MenuId,
    IReadOnlyList<Guid> SectionOrder,
    IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> ItemOrder) : IRequest<ErrorOr<Menu>>;

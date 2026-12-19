using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.ArchiveMenu;

public record ArchiveMenuCommand(Guid ActorUserId, Guid MenuId) : IRequest<ErrorOr<Menu>>;

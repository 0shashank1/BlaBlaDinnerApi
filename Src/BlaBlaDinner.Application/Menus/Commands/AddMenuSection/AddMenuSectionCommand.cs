using BlaBlaDinner.Domain.Menu.MenuAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.AddMenuSection;

public record AddMenuSectionCommand(
    Guid ActorUserId,
    Guid MenuId,
    string Name,
    string? CourseType,
    string? Description) : IRequest<ErrorOr<Menu>>;

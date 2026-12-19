using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.CloneMenu;

public class CloneMenuCommandHandler(
    IMenuRepository menuRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<CloneMenuCommand, ErrorOr<Menu>>
{
    public async Task<ErrorOr<Menu>> Handle(CloneMenuCommand request, CancellationToken cancellationToken)
    {
        var menuId = MenuId.Create(request.MenuId);
        if (menuId.IsError) return menuId.Errors;
        var menu = await menuRepository.FindByIdAsync(menuId.Value, cancellationToken);
        if (menu is null) return Errors.Common.NotFound("Menu.NotFound", "Menu was not found.");

        var cloned = menu.Clone(request.ActorUserId, dateTimeProvider.UtcNow);
        if (cloned.IsError) return cloned.Errors;

        await menuRepository.AddAsync(cloned.Value, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return cloned.Value;
    }
}

using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.RemoveMenuItem;

public class RemoveMenuItemCommandHandler(
    IMenuRepository menuRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<RemoveMenuItemCommand, ErrorOr<Menu>>
{
    public async Task<ErrorOr<Menu>> Handle(RemoveMenuItemCommand request, CancellationToken cancellationToken)
    {
        var menuId = MenuId.Create(request.MenuId);
        if (menuId.IsError) return menuId.Errors;
        var sectionId = MenuSectionId.Create(request.SectionId);
        if (sectionId.IsError) return sectionId.Errors;
        var itemId = MenuItemId.Create(request.ItemId);
        if (itemId.IsError) return itemId.Errors;

        var menu = await menuRepository.FindByIdAsync(menuId.Value, cancellationToken);
        if (menu is null) return Errors.Common.NotFound("Menu.NotFound", "Menu was not found.");
        var expectedVersion = menu.Version;

        var result = menu.RemoveItem(sectionId.Value, itemId.Value, request.ActorUserId, dateTimeProvider.UtcNow);
        if (result.IsError) return result.Errors;

        await menuRepository.SaveAsync(menu, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return menu;
    }
}

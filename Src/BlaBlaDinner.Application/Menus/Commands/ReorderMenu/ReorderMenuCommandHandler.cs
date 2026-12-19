using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.ReorderMenu;

public class ReorderMenuCommandHandler(
    IMenuRepository menuRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<ReorderMenuCommand, ErrorOr<Menu>>
{
    public async Task<ErrorOr<Menu>> Handle(ReorderMenuCommand request, CancellationToken cancellationToken)
    {
        var menuId = MenuId.Create(request.MenuId);
        if (menuId.IsError) return menuId.Errors;

        var menu = await menuRepository.FindByIdAsync(menuId.Value, cancellationToken);
        if (menu is null) return Errors.Common.NotFound("Menu.NotFound", "Menu was not found.");
        var expectedVersion = menu.Version;

        var sectionOrder = new List<MenuSectionId>();
        foreach (var id in request.SectionOrder)
        {
            var parsed = MenuSectionId.Create(id);
            if (parsed.IsError) return parsed.Errors;
            sectionOrder.Add(parsed.Value);
        }

        var itemOrder = new Dictionary<MenuSectionId, IReadOnlyList<MenuItemId>>();
        foreach (var (sectionId, itemIds) in request.ItemOrder)
        {
            var parsedSection = MenuSectionId.Create(sectionId);
            if (parsedSection.IsError) return parsedSection.Errors;
            var parsedItems = new List<MenuItemId>();
            foreach (var itemId in itemIds)
            {
                var parsedItem = MenuItemId.Create(itemId);
                if (parsedItem.IsError) return parsedItem.Errors;
                parsedItems.Add(parsedItem.Value);
            }
            itemOrder[parsedSection.Value] = parsedItems;
        }

        var result = menu.Reorder(sectionOrder, itemOrder, request.ActorUserId, dateTimeProvider.UtcNow);
        if (result.IsError) return result.Errors;

        await menuRepository.SaveAsync(menu, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return menu;
    }
}

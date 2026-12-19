using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Menus.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.UpdateMenuItem;

public class UpdateMenuItemCommandHandler(
    IMenuRepository menuRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<UpdateMenuItemCommand, ErrorOr<Menu>>
{
    public async Task<ErrorOr<Menu>> Handle(UpdateMenuItemCommand request, CancellationToken cancellationToken)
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

        var dietaryTags = MenuParsing.ParseDietaryTags(request.DietaryTags);
        if (dietaryTags.IsError) return dietaryTags.Errors;
        var allergens = MenuParsing.ParseAllergens(request.Allergens);
        if (allergens.IsError) return allergens.Errors;
        var spiceLevel = MenuParsing.ParseSpiceLevel(request.SpiceLevel);
        if (spiceLevel.IsError) return spiceLevel.Errors;

        var result = menu.UpdateItem(
            sectionId.Value,
            itemId.Value,
            request.Name,
            request.Description ?? string.Empty,
            dietaryTags.Value,
            allergens.Value,
            spiceLevel.Value,
            request.ActorUserId,
            dateTimeProvider.UtcNow);
        if (result.IsError) return result.Errors;

        await menuRepository.SaveAsync(menu, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return menu;
    }
}

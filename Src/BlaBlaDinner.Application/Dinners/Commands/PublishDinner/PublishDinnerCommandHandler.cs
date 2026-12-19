using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;
using MediatR;
using MenuIdVo = BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects.MenuId;

namespace BlaBlaDinner.Application.Dinners.Commands.PublishDinner;

public class PublishDinnerCommandHandler(
    IDinnerRepository dinnerRepository,
    IMenuRepository menuRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<PublishDinnerCommand, ErrorOr<Dinner>>
{
    public async Task<ErrorOr<Dinner>> Handle(PublishDinnerCommand request, CancellationToken cancellationToken)
    {
        var dinnerId = DinnerId.Create(request.DinnerId);
        if (dinnerId.IsError) return dinnerId.Errors;
        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null) return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");
        var expectedVersion = dinner.Version;

        var menuId = MenuIdVo.Create(dinner.MenuRef.MenuId);
        if (menuId.IsError) return menuId.Errors;
        var menu = await menuRepository.FindByIdAsync(menuId.Value, cancellationToken);
        if (menu is null) return Errors.Common.NotFound("Menu.NotFound", "Menu was not found.");
        if (menu.HostId.Value != dinner.HostId.Value) return Errors.Menu.NotOwner;

        // Capture snapshot from the current live menu (domain enforces ACTIVE).
        var menuSnapshot = BlaBlaDinner.Domain.Menu.MenuAggregate.Services.MenuSnapshotFactory.Capture(menu, dateTimeProvider.UtcNow);
        if (menuSnapshot.IsError) return menuSnapshot.Errors;

        // Translate Menu-context snapshot into Dinner-context snapshot (separate published-language type).
        var dinnerSnapshot = MenuSnapshot.Create(
            menuSnapshot.Value.Title,
            menuSnapshot.Value.Cuisine,
            menuSnapshot.Value.SourceMenuId.Value,
            menuSnapshot.Value.SourceVersion,
            menuSnapshot.Value.CapturedAtUtc,
            menuSnapshot.Value.Sections.Select(s => new MenuSectionSnapshot(
                s.Name,
                s.CourseType,
                s.Description,
                s.DisplayOrder,
                s.Items.Select(i => new MenuItemSnapshot(
                    i.Name,
                    i.Description,
                    i.DisplayOrder,
                    i.DietaryTags.ToList(),
                    i.Allergens.ToList(),
                    i.SpiceLevel)).ToList())));
        if (dinnerSnapshot.IsError) return dinnerSnapshot.Errors;

        var result = dinner.Publish(dinnerSnapshot.Value, menu.Status == BlaBlaDinner.Domain.Menu.MenuAggregate.Enums.MenuStatus.Active, request.ActorUserId, dateTimeProvider.UtcNow);
        if (result.IsError) return result.Errors;

        await dinnerRepository.SaveAsync(dinner, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return dinner;
    }
}

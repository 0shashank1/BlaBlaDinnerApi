using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Menus.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.AddMenuSection;

public class AddMenuSectionCommandHandler(
    IMenuRepository menuRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<AddMenuSectionCommand, ErrorOr<Menu>>
{
    public async Task<ErrorOr<Menu>> Handle(AddMenuSectionCommand request, CancellationToken cancellationToken)
    {
        var menuId = MenuId.Create(request.MenuId);
        if (menuId.IsError) return menuId.Errors;
        var menu = await menuRepository.FindByIdAsync(menuId.Value, cancellationToken);
        if (menu is null) return Errors.Common.NotFound("Menu.NotFound", "Menu was not found.");
        var expectedVersion = menu.Version;

        var courseType = MenuParsing.ParseCourseType(request.CourseType);
        if (courseType.IsError) return courseType.Errors;

        var result = menu.AddSection(request.Name, courseType.Value, request.Description, request.ActorUserId, dateTimeProvider.UtcNow);
        if (result.IsError) return result.Errors;

        await menuRepository.SaveAsync(menu, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return menu;
    }
}

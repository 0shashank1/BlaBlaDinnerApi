using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.CreateMenu;

public class CreateMenuCommandHandler(
    IMenuRepository menuRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<CreateMenuCommand, ErrorOr<Menu>>
{
    private const string DefaultCuisine = "UNKNOWN";

    private readonly IMenuRepository _menuRepository = menuRepository;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

    public async Task<ErrorOr<Menu>> Handle(
        CreateMenuCommand request,
        CancellationToken cancellationToken)
    {
        var hostId = HostId.Create(request.HostId);
        if (hostId.IsError)
        {
            return hostId.Errors;
        }

        var title = MenuTitle.Create(request.Name);
        if (title.IsError)
        {
            return title.Errors;
        }

        var cuisine = Cuisine.Create(DefaultCuisine);
        if (cuisine.IsError)
        {
            return cuisine.Errors;
        }

        var utcNow = _dateTimeProvider.UtcNow;
        var menuResult = Menu.Create(
            hostId.Value, title.Value, request.Description, cuisine.Value, utcNow);
        if (menuResult.IsError)
        {
            return menuResult.Errors;
        }

        var menu = menuResult.Value;
        foreach (var sectionRequest in request.Sections)
        {
            var sectionResult = menu.AddSection(
                sectionRequest.Name,
                CourseType.Other,
                sectionRequest.Description,
                hostId.Value.Value,
                utcNow);
            if (sectionResult.IsError)
            {
                return sectionResult.Errors;
            }

            foreach (var itemRequest in sectionRequest.Items)
            {
                var itemResult = menu.AddItem(
                    sectionResult.Value.Id,
                    itemRequest.Name,
                    itemRequest.Description,
                    [],
                    [],
                    SpiceLevel.None,
                    hostId.Value.Value,
                    utcNow);
                if (itemResult.IsError)
                {
                    return itemResult.Errors;
                }
            }
        }

        await _menuRepository.AddAsync(menu, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return menu;
    }
}

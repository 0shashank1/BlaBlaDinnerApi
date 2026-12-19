using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Menus.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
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
        var actorHostId = HostId.Create(request.ActorUserId);
        if (actorHostId.IsError)
        {
            return actorHostId.Errors;
        }

        // Compatibility: legacy route passes hostId in path; it must match the token.
        if (!string.IsNullOrWhiteSpace(request.HostId))
        {
            var routeHostId = HostId.Create(request.HostId);
            if (routeHostId.IsError)
            {
                return routeHostId.Errors;
            }

            if (routeHostId.Value != actorHostId.Value)
            {
                return Errors.Menu.NotOwner;
            }
        }

        var title = MenuTitle.Create(request.Title);
        if (title.IsError)
        {
            return title.Errors;
        }

        var cuisine = Cuisine.Create(string.IsNullOrWhiteSpace(request.Cuisine) ? DefaultCuisine : request.Cuisine);
        if (cuisine.IsError)
        {
            return cuisine.Errors;
        }

        var utcNow = _dateTimeProvider.UtcNow;
        var menuResult = Menu.Create(
            actorHostId.Value, title.Value, request.Description ?? string.Empty, cuisine.Value, utcNow);
        if (menuResult.IsError)
        {
            return menuResult.Errors;
        }

        var menu = menuResult.Value;
        foreach (var sectionRequest in request.Sections ?? [])
        {
            var courseType = MenuParsing.ParseCourseType(sectionRequest.CourseType);
            if (courseType.IsError)
            {
                return courseType.Errors;
            }

            var sectionResult = menu.AddSection(
                sectionRequest.Name,
                courseType.Value,
                sectionRequest.Description,
                actorHostId.Value.Value,
                utcNow);
            if (sectionResult.IsError)
            {
                return sectionResult.Errors;
            }

            foreach (var itemRequest in sectionRequest.Items ?? [])
            {
                var dietaryTags = MenuParsing.ParseDietaryTags(itemRequest.DietaryTags);
                if (dietaryTags.IsError)
                {
                    return dietaryTags.Errors;
                }

                var allergens = MenuParsing.ParseAllergens(itemRequest.Allergens);
                if (allergens.IsError)
                {
                    return allergens.Errors;
                }

                var spiceLevel = MenuParsing.ParseSpiceLevel(itemRequest.SpiceLevel);
                if (spiceLevel.IsError)
                {
                    return spiceLevel.Errors;
                }

                var itemResult = menu.AddItem(
                    sectionResult.Value.Id,
                    itemRequest.Name,
                    itemRequest.Description ?? string.Empty,
                    dietaryTags.Value,
                    allergens.Value,
                    spiceLevel.Value,
                    actorHostId.Value.Value,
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

using BlaBlaDinner.Application.Menus.Commands.CreateMenu;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Entities;
using Mapster;

using MenuContracts = BlaBlaDinner.Contracts.Menus;

namespace BlaBlaDinner.Api.Common.Mapping;

public class MenuMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<MenuContracts.CreateMenuRequest, CreateMenuCommand>()
            .Map(dest => dest.ActorUserId, _ => Guid.Empty)
            .Map(dest => dest.HostId, _ => (string?)null)
            .Map(dest => dest.Title, src => src.Title)
            .Map(dest => dest.Description, src => src.Description)
            .Map(dest => dest.Cuisine, src => src.Cuisine)
            .Map(dest => dest.Sections, src => src.Sections ?? new());

        config.NewConfig<MenuContracts.CreateMenuSectionRequest, CreateMenuSectionCommand>()
            .Map(dest => dest.Name, src => src.Name)
            .Map(dest => dest.CourseType, src => src.CourseType)
            .Map(dest => dest.Description, src => src.Description)
            .Map(dest => dest.Items, src => src.Items ?? new());

        config.NewConfig<MenuContracts.CreateMenuItemRequest, CreateMenuItemCommand>()
            .Map(dest => dest.Name, src => src.Name)
            .Map(dest => dest.Description, src => src.Description)
            .Map(dest => dest.DietaryTags, src => src.DietaryTags)
            .Map(dest => dest.Allergens, src => src.Allergens)
            .Map(dest => dest.SpiceLevel, src => src.SpiceLevel);

        config.NewConfig<Menu, MenuContracts.MenuResponse>()
            .Map(dest => dest.Id, src => src.Id.Value.ToString())
            .Map(dest => dest.HostId, src => src.HostId.Value.ToString())
            .Map(dest => dest.Title, src => src.Title.Value)
            .Map(dest => dest.Description, src => src.Description)
            .Map(dest => dest.Cuisine, src => src.Cuisine.Value)
            .Map(dest => dest.Status, src => src.Status.Name)
            .Map(dest => dest.Version, src => src.Version)
            .Map(dest => dest.ClonedFrom, src => src.ClonedFrom == null ? null : src.ClonedFrom.Value.ToString())
            .Map(dest => dest.Sections, src => src.Sections)
            .Map(dest => dest.CreatedAtUtc, src => src.CreatedAtUtc)
            .Map(dest => dest.UpdatedAtUtc, src => src.UpdatedAtUtc);

        config.NewConfig<MenuSection, MenuContracts.MenuSectionResponse>()
            .Map(dest => dest.Id, src => src.Id.Value.ToString())
            .Map(dest => dest.Name, src => src.Name)
            .Map(dest => dest.CourseType, src => src.CourseType.Name)
            .Map(dest => dest.Description, src => src.Description)
            .Map(dest => dest.DisplayOrder, src => src.DisplayOrder.Value)
            .Map(dest => dest.Items, src => src.Items);

        config.NewConfig<MenuItem, MenuContracts.MenuItemResponse>()
            .Map(dest => dest.Id, src => src.Id.Value.ToString())
            .Map(dest => dest.Name, src => src.Name)
            .Map(dest => dest.Description, src => src.Description)
            .Map(dest => dest.DisplayOrder, src => src.DisplayOrder.Value)
            .Map(dest => dest.DietaryTags, src => src.DietaryTags.Select(t => t.Name).ToList())
            .Map(dest => dest.Allergens, src => src.Allergens.Select(a => a.Name).ToList())
            .Map(dest => dest.SpiceLevel, src => src.SpiceLevel.Name);
    }
}

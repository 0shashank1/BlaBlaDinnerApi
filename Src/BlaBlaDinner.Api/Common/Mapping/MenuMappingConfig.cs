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
        config.NewConfig<(MenuContracts.CreateMenuRequest Request, string HostId), CreateMenuCommand>()
            .Map(dest => dest.HostId, src => src.HostId)
            .Map(dest => dest.Name, src => src.Request.Name)
            .Map(dest => dest.Description, src => src.Request.Description)
            .Map(dest => dest.Sections, src => src.Request.Sections);

        config.NewConfig<Menu, MenuContracts.MenuResponse>()
            .Map(dest => dest.Id, src => src.Id.Value)
            .Map(dest => dest.Name, src => src.Title.Value)
            .Map(dest => dest.Description, src => src.Description)
            .Map(dest => dest.Cuisine, src => src.Cuisine.Value)
            .Map(dest => dest.Status, src => src.Status.Name)
            .Map(dest => dest.Items, src => src.Sections)
            .Map(dest => dest.HostId, src => src.HostId.Value)
            .Map(dest => dest.CreatedDateTime, src => src.CreatedAtUtc)
            .Map(dest => dest.UpdatedDateTime, src => src.UpdatedAtUtc);

        config.NewConfig<MenuSection, MenuContracts.MenuSectionResponse>()
            .Map(dest => dest.Id, src => src.Id.Value)
            .Map(dest => dest.Name, src => src.Name)
            .Map(dest => dest.Description, src => src.Description ?? string.Empty)
            .Map(dest => dest.Items, src => src.Items);

        config.NewConfig<MenuItem, MenuContracts.MenuItemResponse>()
            .Map(dest => dest.Id, src => src.Id.Value)
            .Map(dest => dest.Name, src => src.Name)
            .Map(dest => dest.Description, src => src.Description);
    }
}

using Mapster;
using Menus = BlaBlaDinner.Contracts.Menus ;
using BlaBlaDinner.Application.Menus.Commands.CreateMenu;
using BlaBlaDinner.Domain.MenuAggregate;
using BlaBlaDinner.Domain.MenuAggregate.Entities;

namespace BlaBlaDinner.Api.Common.Mapping;

public class MenuMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {

        config.NewConfig<(Menus.CreateMenuRequest Request, string HostId), CreateMenuCommand>()
            .Map(dest => dest.HostId, src => src.HostId)
            .Map(dest => dest, src => src.Request);


        config.NewConfig<Menu, Menus.MenuResponse>()
            .Map(dest => dest.Id, src => src.Id.Value);

        config.NewConfig<MenuSection, Menus.MenuSectionResponse>();
    }
}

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
            .Map(dest => dest.Id, src => src.Id.Value)
            .Map(dest => dest.AverageRating, src => src.AverageRating.Value)
            .Map(dest => dest.HostId, src => src.HostId.Value)
            .Map(dest => dest.DinnerIds, src => src.DinnerIds.Select(dinnerId => dinnerId.Value))
            .Map(dest => dest.MenuReviewIds, src => src.MenuReviewIds.Select(menuReviewId => menuReviewId.Value));

        config.NewConfig<MenuSection, Menus.MenuSectionResponse>()
            .Map(dest => dest.Id, src => src.Id.Value);

        config.NewConfig<MenuItem, Menus.MenuItemResponse>()
            .Map(dest => dest.Id, src => src.Id.Value);
    }
}

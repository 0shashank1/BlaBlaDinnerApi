using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Queries.GetMenu;

public class GetMenuQueryHandler(IMenuRepository menuRepository)
    : IRequestHandler<GetMenuQuery, ErrorOr<Menu>>
{
    private readonly IMenuRepository _menuRepository = menuRepository;

    public async Task<ErrorOr<Menu>> Handle(GetMenuQuery request, CancellationToken cancellationToken)
    {
        var menuId = MenuId.Create(request.MenuId);
        if (menuId.IsError)
        {
            return menuId.Errors;
        }

        var menu = await _menuRepository.FindByIdAsync(menuId.Value, cancellationToken);
        if (menu is null)
        {
            return Errors.Common.NotFound("Menu.NotFound", "Menu was not found.");
        }

        if (menu.HostId.Value != request.ActorUserId)
        {
            return Errors.Menu.NotOwner;
        }

        return menu;
    }
}

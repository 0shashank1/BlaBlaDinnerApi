using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
using BlaBlaDinner.Domain.MenuAggregate;
using BlaBlaDinner.Domain.MenuAggregate.Entities;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Commands.CreateMenu;

public class CreateMenuCommandHandler(IMenuRepository menuRepository) : IRequestHandler<CreateMenuCommand, ErrorOr<Menu>>
{

    private readonly IMenuRepository _menuRepository = menuRepository;


    Task<ErrorOr<Menu>> IRequestHandler<CreateMenuCommand, ErrorOr<Menu>>.Handle(CreateMenuCommand request, CancellationToken cancellationToken)
    {

        //create a menu object
        Menu menu = Menu.Create(
            HostId.Create(request.HostId),
            name: request.Name,
            request.Description,
            request.Sections.ConvertAll(section => MenuSection.Create(
                section.Name,
                section.Description,
                section.MenuItems.ConvertAll(item => MenuItem.Create(
                    item.Name,
                    item.Description
                ))
            ))
        );
        // persist menu
        _menuRepository.Add(menu);
        // return menu object or error

        return Task.FromResult<ErrorOr<Menu>>(menu);
    }
}

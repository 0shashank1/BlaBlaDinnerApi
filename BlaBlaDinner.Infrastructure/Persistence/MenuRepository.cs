using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.MenuAggregate;
using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Infrastructure.Persistence;

public class MenuRepository : IMenuRepository
{
    private static readonly List<Menu> _menus = [];


    public void Add(Menu menu)
    {
        _menus.Add(menu);
    }

    public Menu? GetMenuById(MenuId menuId)
    {
        return _menus.FirstOrDefault(m => m.Id == menuId);
    }


}

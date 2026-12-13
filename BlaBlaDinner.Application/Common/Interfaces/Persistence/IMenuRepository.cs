using BlaBlaDinner.Domain.MenuAggregate;
using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

public interface IMenuRepository
{
    Menu? GetMenuById(MenuId menuId);

    void Add(Menu menu);
}

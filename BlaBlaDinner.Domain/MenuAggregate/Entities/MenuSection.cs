using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.MenuAggregate.Entities;

public sealed class MenuSection : Entity<MenuSectionId>
{

    private readonly List<MenuItem> _menuItems = [];

    public string Name { get; private set; } = default!;

    public string Description { get; private set; } = default!;

    public IReadOnlyList<MenuItem> MenuItems => _menuItems.AsReadOnly();

    private MenuSection() { }

    private MenuSection(MenuSectionId id,
        string name,
        string description,
        List<MenuItem> menuItems
    ) : base(id)
    {
        Name = name;
        Description = description;
        _menuItems = menuItems;
    }

    public static MenuSection Create(string name, string description, List<MenuItem> menuItems)
    {
        return new MenuSection(MenuSectionId.CreateUnique(), name, description, menuItems ?? []);
    }


}

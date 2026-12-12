using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.MenuAggregate.Entities;

public sealed class MenuSection : Entity<MenuSectionId>
{

    private readonly List<MenuItem> _menuItems = new();

    public string Name { get; }

    public string Description { get; }

    public IReadOnlyList<MenuItem> MenuItems => _menuItems.AsReadOnly();


    private MenuSection(MenuSectionId id, string name, string description) : base(id)
    {
        Name = name;
        Description = description;
    }

    public static MenuSection Create(string name, string description)
    {
        return new MenuSection(MenuSectionId.CreateUnique(), name, description);
    }

}

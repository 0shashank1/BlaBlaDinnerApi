using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.Entities;

/// <summary>A sub-menu (Starters, Mains, …) inside a Menu. I-MNU-3/4/7 are enforced by the root.</summary>
public sealed class MenuSection : Entity<MenuSectionId>
{
    private readonly List<MenuItem> _items = [];

    public string Name { get; private set; } = default!;
    public CourseType CourseType { get; private set; } = default!;
    public string? Description { get; private set; }
    public DisplayOrder DisplayOrder { get; private set; } = default!;
    public IReadOnlyList<MenuItem> Items => _items.AsReadOnly();

    private MenuSection() { }

    private MenuSection(
        MenuSectionId id,
        string name,
        CourseType courseType,
        string? description,
        DisplayOrder displayOrder,
        IEnumerable<MenuItem> items) : base(id)
    {
        Name = name;
        CourseType = courseType;
        Description = description;
        DisplayOrder = displayOrder;
        _items.AddRange(items);
    }

    public static MenuSection Create(string name, CourseType courseType, string? description, DisplayOrder displayOrder) =>
        new(MenuSectionId.CreateUnique(), name, courseType, description, displayOrder, []);

    public void Rename(string name) => Name = name;

    public void SetDescription(string? description) => Description = description;

    public void SetDisplayOrder(DisplayOrder displayOrder) => DisplayOrder = displayOrder;

    public void AddItem(MenuItem item) => _items.Add(item);

    public void RemoveItem(MenuItemId itemId)
    {
        var item = _items.Single(candidate => candidate.Id == itemId);
        _items.Remove(item);
    }

    public void ReplaceItems(IEnumerable<MenuItem> items)
    {
        _items.Clear();
        _items.AddRange(items);
    }

    public MenuSection Clone() => new(
        MenuSectionId.CreateUnique(), Name, CourseType, Description, DisplayOrder,
        Items.Select(item => item.Clone()));
}

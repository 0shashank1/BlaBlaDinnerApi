using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.Entities;

public sealed class MenuItem : Entity<MenuItemId>
{
    public string Name { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    public DisplayOrder DisplayOrder { get; private set; } = default!;
    public IReadOnlyList<DietaryTag> DietaryTags { get; private set; } = [];
    public IReadOnlyList<Allergen> Allergens { get; private set; } = [];
    public SpiceLevel SpiceLevel { get; private set; } = default!;

    private MenuItem() { }

    private MenuItem(
        MenuItemId id,
        string name,
        string description,
        DisplayOrder displayOrder,
        IEnumerable<DietaryTag> dietaryTags,
        IEnumerable<Allergen> allergens,
        SpiceLevel spiceLevel) : base(id)
    {
        Name = name;
        Description = description;
        DisplayOrder = displayOrder;
        DietaryTags = dietaryTags.ToList().AsReadOnly();
        Allergens = allergens.ToList().AsReadOnly();
        SpiceLevel = spiceLevel;
    }

    public static MenuItem Create(
        string name,
        string description,
        DisplayOrder displayOrder,
        IEnumerable<DietaryTag> dietaryTags,
        IEnumerable<Allergen> allergens,
        SpiceLevel spiceLevel) =>
        new(MenuItemId.CreateUnique(), name, description, displayOrder, dietaryTags, allergens, spiceLevel);

    public void Update(
        string name,
        string description,
        IEnumerable<DietaryTag> dietaryTags,
        IEnumerable<Allergen> allergens,
        SpiceLevel spiceLevel)
    {
        Name = name;
        Description = description;
        DietaryTags = dietaryTags.ToList().AsReadOnly();
        Allergens = allergens.ToList().AsReadOnly();
        SpiceLevel = spiceLevel;
    }

    public void SetDisplayOrder(DisplayOrder displayOrder) => DisplayOrder = displayOrder;

    public MenuItem Clone() => new(
        MenuItemId.CreateUnique(), Name, Description, DisplayOrder, DietaryTags, Allergens, SpiceLevel);
}

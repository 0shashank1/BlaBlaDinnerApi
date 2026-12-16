using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

public sealed class MenuItemId : ValueObject
{
    public Guid Value { get; }

    private MenuItemId(Guid value)
    {
        Value = value;
    }

    public static MenuItemId CreateUnique() => new(Guid.CreateVersion7());

    public static ErrorOr<MenuItemId> Create(Guid value)
    {
        if (value == Guid.Empty)
        {
            return Errors.Menu.Invalid("Menu item id", "Menu item id cannot be empty.");
        }

        return new MenuItemId(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static MenuItemId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}

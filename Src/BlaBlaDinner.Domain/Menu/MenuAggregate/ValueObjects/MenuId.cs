using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

public sealed class MenuId : ValueObject
{
    public Guid Value { get; }

    private MenuId(Guid value)
    {
        Value = value;
    }

    public static MenuId CreateUnique() => new(Guid.CreateVersion7());

    public static ErrorOr<MenuId> Create(Guid value)
    {
        if (value == Guid.Empty)
        {
            return Errors.Menu.Invalid("Menu id", "Menu id cannot be empty.");
        }

        return new MenuId(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static MenuId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}

using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

public sealed class MenuSectionId : ValueObject
{
    public Guid Value { get; }

    private MenuSectionId(Guid value)
    {
        Value = value;
    }

    public static MenuSectionId CreateUnique() => new(Guid.CreateVersion7());

    public static ErrorOr<MenuSectionId> Create(Guid value)
    {
        if (value == Guid.Empty)
        {
            return Errors.Menu.Invalid("Menu section id", "Menu section id cannot be empty.");
        }

        return new MenuSectionId(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static MenuSectionId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}

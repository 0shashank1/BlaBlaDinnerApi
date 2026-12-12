using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Menu.ValueObjects;

public sealed class MenuId : ValueObject
{
    Guid Value { get; }

    MenuId(Guid value)
    {
        Value = value;
    }

    public static MenuId CreateUnique()
    {
        return new MenuId(Guid.NewGuid());
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Menu.ValueObjects;

public sealed class MenuSectionId : ValueObject
{
    Guid Value { get; }

    MenuSectionId(Guid value)
    {
        Value = value;
    }

    public static MenuSectionId CreateUnique()
    {
        return new MenuSectionId(Guid.NewGuid());
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

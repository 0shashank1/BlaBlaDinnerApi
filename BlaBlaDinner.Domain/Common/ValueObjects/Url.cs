using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Common.ValueObjects;

public sealed class Url : ValueObject
{
    string Value { get; }

    Url(string value)
    {

        Value = value;
    }

    public static Url CreateUrl()
    {
        return new Url("");
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Common.ValueObjects;

public sealed class Url : ValueObject
{
    public string Value { get; }

    private Url(string value)
    {
        Value = value;
    }

    public static Url Create(string url)
    {
        return new Url(url);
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

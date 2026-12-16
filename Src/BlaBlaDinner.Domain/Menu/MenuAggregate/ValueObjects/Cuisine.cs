using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

public sealed class Cuisine : ValueObject
{
    public string Value { get; }

    private Cuisine(string value)
    {
        Value = value;
    }

    public static Cuisine Create(string cuisine)
    {
        if (string.IsNullOrWhiteSpace(cuisine))
        {
            throw new ArgumentException("Cuisine is required.", nameof(cuisine));
        }

        return new Cuisine(cuisine.Trim().ToUpperInvariant());
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

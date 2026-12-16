using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

public sealed class Cuisine : ValueObject
{
    public string Value { get; }

    private Cuisine(string value)
    {
        Value = value;
    }

    public static ErrorOr<Cuisine> Create(string cuisine)
    {
        if (string.IsNullOrWhiteSpace(cuisine))
        {
            return Errors.Menu.Required("Cuisine");
        }

        return new Cuisine(cuisine.Trim().ToUpperInvariant());
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static Cuisine Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

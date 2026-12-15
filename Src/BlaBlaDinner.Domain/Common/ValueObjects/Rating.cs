using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Common.ValueObjects;

public sealed class Rating : ValueObject
{
    public decimal Value { get; }

    private Rating(decimal value)
    {
        Value = value;
    }

    public static Rating Create(decimal value)
    {
        return new Rating(value);
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

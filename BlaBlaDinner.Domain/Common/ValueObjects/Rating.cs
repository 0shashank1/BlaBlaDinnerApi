using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Common.ValueObjects;

public sealed class Rating : ValueObject
{
    int Value { get; }

    Rating(int value)
    {

        Value = value;
    }

    public static Rating CreateUnique()
    {
        return new Rating(0);
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

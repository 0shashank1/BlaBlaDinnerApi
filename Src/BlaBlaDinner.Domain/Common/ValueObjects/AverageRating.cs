using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Common.ValueObjects;

public sealed class AverageRating : ValueObject
{
    public decimal Value { get; } = 0;

    public long NumRatings { get; } = 0;

    private AverageRating() { }

    private AverageRating(decimal value, long numRatings)
    {
        Value = value;
        NumRatings = numRatings;

    }


    public static AverageRating Create(decimal value, long numRatings)
    {
        return new AverageRating(value, numRatings);
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

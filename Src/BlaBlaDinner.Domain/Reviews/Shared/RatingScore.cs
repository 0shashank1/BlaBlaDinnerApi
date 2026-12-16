using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.Shared;

/// <summary>I-REV-5: an integer score from 1 to 5.</summary>
public sealed class RatingScore : ValueObject
{
    public int Value { get; }
    private RatingScore(int value) => Value = value;

    public static RatingScore Create(int value)
    {
        if (value is < 1 or > 5)
        {
            throw new ArgumentException("Rating score must be between 1 and 5.", nameof(value));
        }

        return new RatingScore(value);
    }

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Reviews.Shared;

/// <summary>I-REV-5: an integer score from 1 to 5.</summary>
public sealed class RatingScore : ValueObject
{
    public int Value { get; }
    private RatingScore(int value) => Value = value;

    public static ErrorOr<RatingScore> Create(int value) => value is < 1 or > 5
        ? Errors.Review.Invalid("Rating score", "Rating score must be between 1 and 5.")
        : new RatingScore(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static RatingScore Rehydrate(int value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

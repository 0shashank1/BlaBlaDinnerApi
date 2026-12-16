using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Profiles.ValueObjects;

/// <summary>
/// Denormalised rating from RatingSummaryUpdated (P16). Never computed inside a profile aggregate:
/// the Reviews context owns the authoritative summary.
/// </summary>
public sealed class RatingSnapshot : ValueObject
{
    public decimal Average { get; }
    public int Count { get; }

    private RatingSnapshot(decimal average, int count)
    {
        Average = average;
        Count = count;
    }

    public static RatingSnapshot Empty => new(0m, 0);

    public static ErrorOr<RatingSnapshot> Create(decimal average, int count)
    {
        if (count < 0)
        {
            return Errors.Profile.Invalid("Rating count", "Rating count cannot be negative.");
        }

        if (average < 0 || average > 5)
        {
            return Errors.Profile.Invalid("Rating average", "Rating average must be between 0 and 5.");
        }

        return new RatingSnapshot(Math.Round(average, 2, MidpointRounding.AwayFromZero), count);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Average;
        yield return Count;
    }
}

using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;

namespace BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate.ValueObjects;

/// <summary>
/// Buckets for scores 1..5. I-REV-10 is structural here: Count and Sum are derived from the
/// buckets, so they can never drift apart.
/// </summary>
public sealed class Distribution : ValueObject
{
    private readonly int[] _buckets;

    private Distribution(int[] buckets) => _buckets = buckets;

    public static Distribution Empty => new(new int[5]);

    public int Count => _buckets.Sum();

    public int Sum => _buckets.Select((count, index) => count * (index + 1)).Sum();

    public int this[int score] => _buckets[score - 1];

    public static ErrorOr<Distribution> Rehydrate(int one, int two, int three, int four, int five)
    {
        var buckets = new[] { one, two, three, four, five };
        return buckets.Any(count => count < 0)
            ? Errors.Review.Invalid("Distribution", "Distribution buckets cannot be negative.")
            : new Distribution(buckets);
    }

    public ErrorOr<Distribution> Add(int score)
    {
        var validScore = Validate(score);
        if (validScore.IsError)
        {
            return validScore.Errors;
        }

        var buckets = Copy();
        buckets[validScore.Value - 1]++;
        return new Distribution(buckets);
    }

    public ErrorOr<Distribution> Remove(int score)
    {
        var validScore = Validate(score);
        if (validScore.IsError)
        {
            return validScore.Errors;
        }

        var buckets = Copy();
        var index = validScore.Value - 1;
        if (buckets[index] == 0)
        {
            return Errors.Review.DistributionUnderflow;
        }

        buckets[index]--;
        return new Distribution(buckets);
    }

    public ErrorOr<Distribution> Replace(int oldScore, int newScore)
    {
        var removed = Remove(oldScore);
        if (removed.IsError)
        {
            return removed.Errors;
        }

        return removed.Value.Add(newScore);
    }

    private static ErrorOr<int> Validate(int score)
    {
        var ratingScore = RatingScore.Create(score);
        return ratingScore.IsError ? ratingScore.Errors : ratingScore.Value.Value;
    }

    private int[] Copy() => (int[])_buckets.Clone();

    public IEnumerable<KeyValuePair<int, int>> Buckets =>
        _buckets.Select((count, index) => new KeyValuePair<int, int>(index + 1, count));

    public override IEnumerable<object> GetEqualityComponents() =>
        _buckets.Select(count => (object)count);
}

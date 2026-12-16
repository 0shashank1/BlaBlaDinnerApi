using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.Shared;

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

    public static Distribution Rehydrate(int one, int two, int three, int four, int five)
    {
        var buckets = new[] { one, two, three, four, five };
        if (buckets.Any(count => count < 0))
        {
            throw new ArgumentException("Distribution buckets cannot be negative.");
        }

        return new Distribution(buckets);
    }

    public Distribution Add(int score)
    {
        var buckets = Copy();
        buckets[Validate(score) - 1]++;
        return new Distribution(buckets);
    }

    public Distribution Remove(int score)
    {
        var buckets = Copy();
        var index = Validate(score) - 1;
        if (buckets[index] == 0)
        {
            throw new InvalidOperationException("DISTRIBUTION_UNDERFLOW: no review at this score to remove.");
        }

        buckets[index]--;
        return new Distribution(buckets);
    }

    public Distribution Replace(int oldScore, int newScore) => Remove(oldScore).Add(newScore);

    private static int Validate(int score) => RatingScore.Create(score).Value;

    private int[] Copy() => (int[])_buckets.Clone();

    public IEnumerable<KeyValuePair<int, int>> Buckets =>
        _buckets.Select((count, index) => new KeyValuePair<int, int>(index + 1, count));

    public override IEnumerable<object> GetEqualityComponents() =>
        _buckets.Select(count => (object)count);
}

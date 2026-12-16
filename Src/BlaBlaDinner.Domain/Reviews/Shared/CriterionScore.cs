using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.Shared;

/// <summary>One optional per-criterion score in a review.</summary>
public sealed class CriterionScore : ValueObject
{
    public Criterion Criterion { get; }
    public RatingScore Score { get; }

    private CriterionScore(Criterion criterion, RatingScore score)
    {
        Criterion = criterion;
        Score = score;
    }

    public static CriterionScore Create(Criterion criterion, RatingScore score) =>
        new(criterion, score);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Criterion;
        yield return Score;
    }
}

using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;

/// <summary>Overall score plus optional per-criterion scores for one review.</summary>
public sealed class Rating : ValueObject
{
    public RatingScore Overall { get; }
    public IReadOnlyList<CriterionScore> Criteria { get; }

    private Rating(RatingScore overall, IEnumerable<CriterionScore> criteria)
    {
        Overall = overall;
        Criteria = criteria.ToList().AsReadOnly();
    }

    public static Rating Create(
        SubjectType subjectType,
        RatingScore overall,
        IEnumerable<CriterionScore> criteria)
    {
        var scores = criteria.ToList();

        // I-REV-5: criteria must be valid for the reviewed subject type, and unique.
        if (scores.Select(score => score.Criterion).Distinct().Count() != scores.Count)
        {
            throw new ArgumentException("A criterion can appear at most once in a review.", nameof(criteria));
        }

        if (scores.Any(score => !score.Criterion.IsAllowedFor(subjectType)))
        {
            throw new ArgumentException(
                $"Criterion is not allowed for {subjectType.Name} reviews.", nameof(criteria));
        }

        return new Rating(overall, scores);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Overall;
        yield return string.Join("|", Criteria.Select(score => $"{score.Criterion.Name}:{score.Score.Value}"));
    }
}

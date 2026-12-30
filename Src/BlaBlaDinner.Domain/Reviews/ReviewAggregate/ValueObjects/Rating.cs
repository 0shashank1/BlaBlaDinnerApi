using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;

namespace BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;

/// <summary>Overall score plus optional per-criterion scores for one review.</summary>
public sealed class Rating : ValueObject
{
    private readonly List<CriterionScore> _criteria = [];

    public RatingScore Overall { get; }
    public IReadOnlyList<CriterionScore> Criteria => _criteria.AsReadOnly();

    // Parameterless constructor for EF Core; Overall is populated from storage on materialization.
    private Rating() => Overall = null!;

    private Rating(RatingScore overall, IEnumerable<CriterionScore> criteria)
    {
        Overall = overall;
        _criteria.AddRange(criteria);
    }

    public static ErrorOr<Rating> Create(
        SubjectType subjectType,
        RatingScore overall,
        IEnumerable<CriterionScore> criteria)
    {
        var scores = criteria.ToList();

        // I-REV-5: criteria must be valid for the reviewed subject type, and unique.
        if (scores.Select(score => score.Criterion).Distinct().Count() != scores.Count)
        {
            return Errors.Review.DuplicateCriterion;
        }

        if (scores.Any(score => !score.Criterion.IsAllowedFor(subjectType)))
        {
            return Errors.Review.Invalid(
                "Criterion", $"Criterion is not allowed for {subjectType.Name} reviews.");
        }

        return new Rating(overall, scores);
    }

    public static Rating Rehydrate(RatingScore overall, IEnumerable<CriterionScore> criteria) =>
        new(overall, criteria);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Overall;
        yield return string.Join("|", Criteria.Select(score => $"{score.Criterion.Name}:{score.Score.Value}"));
    }
}

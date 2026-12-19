using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;

namespace BlaBlaDinner.Application.Reviews.Common;

/// <summary>Validates and converts public criterion scores into the domain value object.</summary>
public static class ReviewCriteriaParser
{
    public static ErrorOr<IReadOnlyList<CriterionScore>> Parse(
        IReadOnlyList<ReviewCriterionData>? data)
    {
        var scores = new List<CriterionScore>();

        foreach (var item in data ?? [])
        {
            var criterion = Enumeration.FromName<Criterion>(item.Criterion ?? string.Empty);
            if (criterion.IsError) return criterion.Errors;

            var score = RatingScore.Create(item.Score);
            if (score.IsError) return score.Errors;

            scores.Add(CriterionScore.Create(criterion.Value, score.Value));
        }

        return scores;
    }
}

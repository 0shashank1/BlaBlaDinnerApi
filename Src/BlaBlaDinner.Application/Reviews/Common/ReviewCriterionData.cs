namespace BlaBlaDinner.Application.Reviews.Common;

/// <summary>Application-layer criterion score, independent of the HTTP contract.</summary>
public record ReviewCriterionData(string Criterion, int Score);

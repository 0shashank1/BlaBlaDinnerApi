using BlaBlaDinner.Domain.Reviews.Events;

namespace BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate.Events;

/// <summary>
/// Published after every accepted rating change. Fans out to DinnerSearchView and the profile
/// rating snapshots (P16). For a composite aggregate id, AggregateId carries the subject id.
/// </summary>
public sealed record RatingSummaryUpdated : DomainEvent
{
    public RatingSummaryUpdated(
        Guid subjectId,
        string subjectType,
        int count,
        int sum,
        decimal average,
        DateTime occurredAtUtc)
    {
        AggregateId = subjectId;
        SubjectType = subjectType;
        Count = count;
        Sum = sum;
        Average = average;
        OccurredAtUtc = occurredAtUtc;
    }

    public string SubjectType { get; init; }
    public int Count { get; init; }
    public int Sum { get; init; }
    public decimal Average { get; init; }
}

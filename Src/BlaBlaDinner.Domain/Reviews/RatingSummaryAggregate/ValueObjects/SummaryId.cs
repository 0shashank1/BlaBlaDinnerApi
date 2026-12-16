using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate.ValueObjects;

/// <summary>Composite identity: subjectType#subjectId, e.g. HOST#7f3c…b001.</summary>
public sealed class SummaryId : ValueObject
{
    public SubjectRef Subject { get; }
    public string Value => $"{Subject.Type.Name}#{Subject.Id}";

    private SummaryId(SubjectRef subject) => Subject = subject;

    public static SummaryId Create(SubjectType type, Guid subjectId) =>
        new(SubjectRef.Create(type, subjectId));

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}

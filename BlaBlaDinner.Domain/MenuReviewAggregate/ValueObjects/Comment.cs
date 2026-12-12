using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.MenuReviewAggregate.ValueObjects;

public sealed class Comment : ValueObject
{
    String Value { get; }

    Comment(String value)
    {
        Value = value;
    }

    public static Comment Create(string comment)
    {
        return new Comment(comment);
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

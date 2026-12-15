using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.UserAggregate;

public sealed class UserId : ValueObject
{
    public Guid Value { get; }

    UserId(Guid value)
    {
        Value = value;
    }

    public static UserId Create(Guid guid)
    {
        return new UserId(guid);
    }

    public static UserId CreateUnique()
    {
        return new UserId(Guid.NewGuid());
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

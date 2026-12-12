using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.HostAggregate.ValueObjects;

public sealed class HostId : ValueObject
{
    Guid Value { get; }

    HostId(Guid value)
    {
        Value = value;
    }

    public static HostId CreateUnique()
    {
        return new HostId(Guid.NewGuid());
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

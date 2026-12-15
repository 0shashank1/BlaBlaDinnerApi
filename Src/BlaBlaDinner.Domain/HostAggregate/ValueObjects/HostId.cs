using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.HostAggregate.ValueObjects;

public sealed class HostId : ValueObject
{
    public Guid Value { get; }

    private HostId(Guid value)
    {
        Value = value;
    }

    public static HostId CreateUnique()
    {
        return new HostId(Guid.NewGuid());
    }

    public static HostId Create(string value)
    {
        return new HostId(Guid.Parse(value));
    }
    public static HostId Create(Guid value)
    {
        return new HostId(value);
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

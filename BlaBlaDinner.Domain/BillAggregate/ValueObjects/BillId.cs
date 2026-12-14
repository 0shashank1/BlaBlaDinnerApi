using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.BillAggregate.ValueObjects;

public sealed class BillId : ValueObject
{
    public Guid Value { get; }

    BillId(Guid value)
    {
        Value = value;
    }

    public static BillId Create(Guid value)
    {
        return new BillId(value);
    }

    public static BillId CreateUnique()
    {
        return new BillId(Guid.NewGuid());
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

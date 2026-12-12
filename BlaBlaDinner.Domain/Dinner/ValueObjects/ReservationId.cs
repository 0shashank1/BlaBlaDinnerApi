using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Dinner.ValueObjects;

public sealed class ReservationId : ValueObject
{
    Guid Value { get; }

    ReservationId(Guid value)
    {
        Value = value;
    }

    public static ReservationId CreateUnique()
    {
        return new ReservationId(Guid.NewGuid());
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

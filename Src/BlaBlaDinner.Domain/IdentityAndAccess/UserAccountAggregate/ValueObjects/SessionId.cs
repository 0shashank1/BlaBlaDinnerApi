using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

public sealed class SessionId : ValueObject
{
    public Guid Value { get; }

    private SessionId(Guid value)
    {
        Value = value;
    }

    public static SessionId CreateUnique() => new(Guid.CreateVersion7());

    public static SessionId Create(Guid value)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("Session id cannot be empty.", nameof(value));
        }

        return new SessionId(value);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}

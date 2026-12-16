using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

public sealed class SessionId : ValueObject
{
    public Guid Value { get; }

    private SessionId(Guid value)
    {
        Value = value;
    }

    public static SessionId CreateUnique() => new(Guid.CreateVersion7());

    public static ErrorOr<SessionId> Create(Guid value)
    {
        if (value == Guid.Empty)
        {
            return Errors.IdentityAndAccess.Invalid("Session id", "Id cannot be empty.");
        }

        return new SessionId(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static SessionId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}

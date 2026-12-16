using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;

/// <summary>
/// Guest identity is a typed wrapper of the same UUID v7 as the UserAccount id (1:1 shared key).
/// The Profiles context references IAM by identity only.
/// </summary>
public sealed class GuestId : ValueObject
{
    public Guid Value { get; }

    private GuestId(Guid value)
    {
        Value = value;
    }

    public static GuestId Create(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id cannot be empty.", nameof(userId));
        }

        return new GuestId(userId);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}

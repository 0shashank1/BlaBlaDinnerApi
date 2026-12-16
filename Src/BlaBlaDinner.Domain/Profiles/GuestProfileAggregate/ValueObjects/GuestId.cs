using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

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

    public static ErrorOr<GuestId> Create(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            return Errors.Profile.Invalid("User id", "Id cannot be empty.");
        }

        return new GuestId(userId);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static GuestId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString();
}

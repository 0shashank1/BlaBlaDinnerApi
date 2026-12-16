using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

/// <summary>
/// The result of hashing a password with Argon2id. The plain password never enters the domain
/// model; the application layer uses a PasswordHasher port to produce/verify this value.
/// </summary>
public sealed class PasswordHash : ValueObject
{
    public string Value { get; }

    private PasswordHash(string value)
    {
        Value = value;
    }

    public static ErrorOr<PasswordHash> Create(string hash)
    {
        if (string.IsNullOrWhiteSpace(hash))
        {
            return Errors.IdentityAndAccess.Required("Password hash");
        }

        return new PasswordHash(hash);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static PasswordHash Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}

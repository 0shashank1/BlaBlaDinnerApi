using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

/// <summary>
/// Login e-mail. Normalised to lower case so uniqueness (I-IAM-1) is case-insensitive.
/// Never exposed publicly — public identity lives in the Profiles context.
/// </summary>
public sealed class EmailAddress : ValueObject
{
    public const int MaxLength = 200;

    public string Value { get; }

    private EmailAddress(string value)
    {
        Value = value;
    }

    public static ErrorOr<EmailAddress> Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return Errors.IdentityAndAccess.Required("Email");
        }

        var normalized = email.Trim().ToLowerInvariant();

        if (normalized.Length > MaxLength ||
            normalized.Any(char.IsWhiteSpace) ||
            normalized.Count(c => c == '@') != 1 ||
            normalized.StartsWith('@') ||
            normalized.EndsWith('@'))
        {
            return Errors.IdentityAndAccess.Invalid("Email", "Email is not valid.");
        }

        return new EmailAddress(normalized);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static EmailAddress Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

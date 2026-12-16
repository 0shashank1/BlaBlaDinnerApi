using BlaBlaDinner.Domain.Common.Models;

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

    public static EmailAddress Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        var normalized = email.Trim().ToLowerInvariant();

        if (normalized.Length > MaxLength ||
            normalized.Any(char.IsWhiteSpace) ||
            normalized.Count(c => c == '@') != 1 ||
            normalized.StartsWith('@') ||
            normalized.EndsWith('@'))
        {
            throw new ArgumentException("Email is not valid.", nameof(email));
        }

        return new EmailAddress(normalized);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

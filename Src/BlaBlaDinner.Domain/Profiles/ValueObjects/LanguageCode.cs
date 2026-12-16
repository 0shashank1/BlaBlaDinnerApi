using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Profiles.ValueObjects;

public sealed class LanguageCode : ValueObject
{
    public string Value { get; }

    private LanguageCode(string value)
    {
        Value = value;
    }

    public static LanguageCode Create(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Language code is required.", nameof(code));
        }

        var value = code.Trim().ToLowerInvariant();

        if (value.Length is < 2 or > 3 || value.Any(character => !char.IsAsciiLetter(character)))
        {
            throw new ArgumentException("Language code must be a 2-3 letter code.", nameof(code));
        }

        return new LanguageCode(value);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

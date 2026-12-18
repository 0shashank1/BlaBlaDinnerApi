using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Profiles.ValueObjects;

public sealed class LanguageCode : ValueObject
{
    public string Value { get; }

    private LanguageCode(string value)
    {
        Value = value;
    }

    public static ErrorOr<LanguageCode> Create(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Errors.Profile.Required("Language code");
        }

        var value = code.Trim().ToLowerInvariant();
        var parts = value.Split('-');

        var languageIsValid = parts[0].Length is >= 2 and <= 3 &&
            parts[0].All(char.IsAsciiLetter);
        var regionIsValid = parts.Length == 1 ||
            (parts.Length == 2 &&
             parts[1].Length == 2 &&
             parts[1].All(char.IsAsciiLetter));

        if (!languageIsValid || !regionIsValid)
        {
            return Errors.Profile.Invalid(
                "Language code",
                "Language code must be a 2-3 letter code with an optional 2-letter region (for example, 'en-IN').");
        }

        return new LanguageCode(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static LanguageCode Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}

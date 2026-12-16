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

        if (value.Length is < 2 or > 3 || value.Any(character => !char.IsAsciiLetter(character)))
        {
            return Errors.Profile.Invalid("Language code", "Language code must be a 2-3 letter code.");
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

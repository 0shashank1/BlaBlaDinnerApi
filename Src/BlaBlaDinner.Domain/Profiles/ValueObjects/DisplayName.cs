using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Profiles.ValueObjects;

/// <summary>Public display name, 2..50 characters (the only identity field shown publicly).</summary>
public sealed class DisplayName : ValueObject
{
    public const int MinLength = 2;
    public const int MaxLength = 50;

    public string Value { get; }

    private DisplayName(string value)
    {
        Value = value;
    }

    public static ErrorOr<DisplayName> Create(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return Errors.Profile.Required("Display name");
        }

        var value = displayName.Trim();

        if (value.Length < MinLength || value.Length > MaxLength)
        {
            return Errors.Profile.Invalid(
                "Display name",
                $"Display name must be between {MinLength} and {MaxLength} characters.");
        }

        return new DisplayName(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static DisplayName Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
